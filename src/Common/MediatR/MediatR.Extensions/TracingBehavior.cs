using System.Diagnostics;
using System.Text.Json;
using Dilcore.MediatR.Abstractions;
using Microsoft.Extensions.Hosting;

namespace Dilcore.MediatR.Extensions;

public class TracingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly ActivitySource ActivitySource = new("Application.Operations");

    // Cache reflection results per TRequest type
    private static readonly string RequestName = typeof(TRequest).Name;
    private static readonly string RequestFullName = typeof(TRequest).FullName ?? typeof(TRequest).Name;
    private static readonly bool IsCommand;
    private static readonly bool IsQuery;
    private static readonly string ActivityName;
    private static readonly ActivityKind ActivityKind;

    static TracingBehavior()
    {
        var type = typeof(TRequest);
        var interfaces = type.GetInterfaces();

        IsCommand = interfaces.Any(i =>
            i == typeof(ICommand) ||
            (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>)));

        IsQuery = !IsCommand && interfaces.Any(i =>
            (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQuery<>)));

        ActivityName = IsCommand ? $"Command: {RequestName}" :
                       IsQuery ? $"Query: {RequestName}" :
                       $"MediatR: {RequestName}";

        ActivityKind = IsQuery ? ActivityKind.Client : ActivityKind.Internal;
    }

    private readonly IHostEnvironment _environment;

    public TracingBehavior(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity(ActivityName, ActivityKind);

        TryEnrichActivity(activity, request);

        try
        {
            return await next(cancellationToken);
        }
        catch (Exception ex)
        {
            RecordActivityFailure(activity, ex);
            throw;
        }
    }

    private void TryEnrichActivity(Activity? activity, TRequest request)
    {
        if (activity is null)
        {
            return;
        }

        EnrichActivitySafely(activity, request);
    }

    private void EnrichActivitySafely(Activity activity, TRequest request)
    {
        try
        {
            EnrichActivity(activity, request);
        }
        catch (Exception ex)
        {
            activity.SetTag("mediatr.enrich_error", ex.GetType().FullName);
            activity.SetTag("mediatr.enrich_error_message", ex.Message);
        }
    }

    private static void RecordActivityFailure(Activity? activity, Exception ex)
    {
        if (activity is null)
        {
            return;
        }

        activity.SetStatus(ActivityStatusCode.Error, ex.Message);
        activity.AddEvent(new ActivityEvent("exception"));
    }

    private void EnrichActivity(Activity activity, TRequest request)
    {
        activity.SetTag("mediatr.request_name", RequestName);
        activity.SetTag("mediatr.request_type", RequestFullName);

        if (!IsQuery)
        {
            return;
        }

        activity.SetTag("db.system", "mediatr");

        if (_environment.IsProduction())
        {
            return;
        }

        activity.SetTag("db.statement", JsonSerializer.Serialize(request));
    }
}
