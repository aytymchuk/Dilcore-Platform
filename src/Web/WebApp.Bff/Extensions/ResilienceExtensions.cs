using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.PlatformApi;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Dilcore.WebApp.Bff.Extensions;

/// <summary>
/// Smooths over short blips. Waiting for an API that is starting is left to the React app, where
/// the user sees it and can cancel. So there is no timeout or circuit breaker here.
/// </summary>
internal static class ResilienceExtensions
{
    public static void AddTransientFailureRetry(this IHttpClientBuilder client)
    {
        client.AddResilienceHandler(PlatformApiConstants.RetryPipelineName, Configure);
    }

    private static void Configure(
        ResiliencePipelineBuilder<HttpResponseMessage> pipeline,
        ResilienceHandlerContext context)
    {
        var loggers = context.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var log = new RetryLog(loggers.CreateLogger(typeof(ResilienceExtensions)));

        pipeline.AddRetry(Options(log));
    }

    private static HttpRetryStrategyOptions Options(RetryLog log)
    {
        var handling = new RetryHandling(log);

        return new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = PlatformApiConstants.RetryAttempts,
            Delay = PlatformApiConstants.RetryDelay,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            // An API asking for a long pause would hold the browser's request open.
            ShouldRetryAfterHeader = false,
            ShouldHandle = handling.ShouldRetryAsync,
            OnRetry = log.AttemptFailedAsync
        };
    }
}