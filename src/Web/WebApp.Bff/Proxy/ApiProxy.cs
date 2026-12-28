using Dilcore.Results.Abstractions;
using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Constants;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>
/// Forwards a request of the signed-in React app to one API, and gives it up when the browser does.
/// Only the client's handlers repeat anything.
/// </summary>
internal sealed class ApiProxy(
    BackendApi api,
    IHttpForwarder forwarder,
    IHttpMessageHandlerFactory handlers,
    ForwarderRequestConfig requestConfig)
{
    private readonly ApiTransformer _transformer = new(api.PathPrefix);

    public Task HandleAsync(HttpContext context)
    {
        context.Response.OnStarting(ForbidStoringAsync, context);
        if (SpaRequestRules.IsNotAppFetch(context.Request))
        {
            return RefuseAsync(context);
        }

        if (IsSignedOut(context))
        {
            return AskToSignInAsync(context);
        }

        if (HasHiddenSeparator(context.Request.Path))
        {
            return TypedResults.NotFound().ExecuteAsync(context);
        }

        return api.BaseUrl is { } baseUrl ? ForwardAsync(context, baseUrl) : ReportNoAddressAsync(context);
    }

    private async Task ForwardAsync(HttpContext context, Uri baseUrl)
    {
        // A new invoker each time, over a handler that the factory keeps and replaces.
        var handler = handlers.CreateHandler(api.ClientName);
        using var client = new HttpMessageInvoker(handler, disposeHandler: false);
        var error = await forwarder.SendAsync(context, baseUrl.AbsoluteUri, client, requestConfig, _transformer);
        if (CanStillAnswer(context, error))
        {
            await ReportFailureAsync(context);
        }
    }

    // A browser that has left, or an answer that is half sent, cannot be told anything.
    private static bool CanStillAnswer(HttpContext context, ForwarderError error)
    {
        var hasFailed = error != ForwarderError.None;
        var isListening = !context.RequestAborted.IsCancellationRequested;

        return hasFailed && isListening && !context.Response.HasStarted;
    }

    private static Task ReportFailureAsync(HttpContext context)
    {
        if (IsTimeout(context))
        {
            return BffProblems.WriteAsync(
                context,
                StatusCodes.Status504GatewayTimeout,
                ProblemDetailsConstants.Timeout,
                "The server took too long to answer.");
        }

        return BffProblems.WriteAsync(
            context,
            context.Response.StatusCode,
            ProblemDetailsConstants.ServiceUnavailable,
            "The server could not be reached.");
    }

    // A body that stalls is given up by the same timer, but the forwarder answers 502 for it.
    private static bool IsTimeout(HttpContext context)
    {
        var isGatewayTimeout = context.Response.StatusCode == StatusCodes.Status504GatewayTimeout;
        var cause = context.GetForwarderErrorFeature()?.Exception;

        return isGatewayTimeout || cause is OperationCanceledException;
    }

    private static Task ForbidStoringAsync(object state)
    {
        ((HttpContext)state).Response.Headers.CacheControl = CacheConstants.NoStore;

        return Task.CompletedTask;
    }

    private static Task RefuseAsync(HttpContext context) => BffProblems.WriteAsync(
        context, StatusCodes.Status403Forbidden, ProblemDetailsConstants.Forbidden, "This request is not allowed.");

    private static Task AskToSignInAsync(HttpContext context) => BffProblems.WriteAsync(
        context, StatusCodes.Status401Unauthorized, ProblemDetailsConstants.Unauthorized, "You are not signed in.");

    private static Task ReportNoAddressAsync(HttpContext context) => BffProblems.WriteAsync(
        context,
        StatusCodes.Status503ServiceUnavailable,
        ProblemDetailsConstants.ServiceUnavailable,
        "The server is not set up.");

    // Whoever decodes one later could read the path as leading out of the allowed areas.
    private static bool HasHiddenSeparator(PathString path)
    {
        var value = path.Value ?? string.Empty;

        return ProxyConstants.HiddenSeparators.Any(
            separator => value.Contains(separator, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsSignedOut(HttpContext context) => context.User.Identity?.IsAuthenticated != true;
}