using Dilcore.Results.Abstractions;
using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>
/// Forwards a request of the signed-in React app to the Platform API. It sends each request once,
/// and gives it up when the browser does.
/// </summary>
internal sealed class PlatformApiProxy(
    IHttpForwarder forwarder,
    ForwarderRequestConfig requestConfig,
    PlatformApiSettings settings) : IDisposable
{
    private readonly HttpMessageInvoker _client = new(CreateHandler());
    private readonly PlatformApiTransformer _transformer = new();

    public Task HandleAsync(HttpContext context)
    {
        context.Response.Headers.CacheControl = CacheConstants.NoStore;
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

        return settings.BaseUrl is { } baseUrl ? ForwardAsync(context, baseUrl) : ReportNoAddressAsync(context);
    }

    public void Dispose() => _client.Dispose();

    private async Task ForwardAsync(HttpContext context, Uri baseUrl)
    {
        var error = await forwarder.SendAsync(context, baseUrl.AbsoluteUri, _client, requestConfig, _transformer);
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
        var status = context.Response.StatusCode;
        if (status == StatusCodes.Status504GatewayTimeout)
        {
            return BffProblems.WriteAsync(
                context, status, ProblemDetailsConstants.Timeout, "The server took too long to answer.");
        }

        return BffProblems.WriteAsync(
            context, status, ProblemDetailsConstants.ServiceUnavailable, "The server could not be reached.");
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

    private static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            UseProxy = false,
            UseCookies = false,
            AllowAutoRedirect = false,
            ConnectTimeout = ProxyConstants.ConnectTimeout
        };
    }
}