using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Proxy;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Retry;

namespace Dilcore.WebApp.Bff.Extensions;

/// <summary>
/// Smooths over short blips. Waiting for an API that is starting is left to the React app, where
/// the user sees it and can cancel. So there is no timeout or circuit breaker here.
/// </summary>
internal static class ResilienceExtensions
{
    public static void AddTransientFailureRetry(this IHttpClientBuilder client)
    {
        client.AddResilienceHandler(ProxyConstants.RetryPipelineName, Configure);
    }

    private static void Configure(ResiliencePipelineBuilder<HttpResponseMessage> pipeline)
    {
        var options = new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = ProxyConstants.RetryAttempts,
            Delay = ProxyConstants.RetryDelay,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            // An API asking for a long pause would hold the browser's request open.
            ShouldRetryAfterHeader = false,
            ShouldHandle = ShouldRetryAsync
        };

        pipeline.AddRetry(options);
    }

    private static ValueTask<bool> ShouldRetryAsync(RetryPredicateArguments<HttpResponseMessage> attempt)
    {
        var request = attempt.Context.GetRequestMessage();
        var canRepeat = request is not null && TransientFailures.CanRepeat(request);

        return ValueTask.FromResult(canRepeat && TransientFailures.IsPassing(attempt.Outcome));
    }
}