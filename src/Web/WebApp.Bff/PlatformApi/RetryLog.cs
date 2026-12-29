using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Constants;
using Polly;
using Polly.Retry;

namespace Dilcore.WebApp.Bff.PlatformApi;

/// <summary>Says what failed and how often it was tried. The query is left out, it may be private.</summary>
internal sealed class RetryLog(ILogger logger)
{
    private const int Attempts = PlatformApiConstants.RetryAttempts + 1;

    public ValueTask AttemptFailedAsync(OnRetryArguments<HttpResponseMessage> retry)
    {
        var request = retry.Context.GetRequestMessage();

        logger.LogApiAttemptFailed(
            retry.Outcome.Exception,
            retry.AttemptNumber + 1,
            Attempts,
            request?.Method,
            UrlOf(request),
            Describe(retry.Outcome),
            (int)retry.RetryDelay.TotalMilliseconds);

        return ValueTask.CompletedTask;
    }

    public void GaveUp(RetryPredicateArguments<HttpResponseMessage> attempt)
    {
        var request = attempt.Context.GetRequestMessage();

        logger.LogApiRetriesExhausted(
            attempt.Outcome.Exception,
            request?.Method,
            UrlOf(request),
            attempt.AttemptNumber + 1,
            Describe(attempt.Outcome));
    }

    private static string? UrlOf(HttpRequestMessage? request) => request?.RequestUri?.GetLeftPart(UriPartial.Path);

    private static string Describe(Outcome<HttpResponseMessage> outcome)
    {
        if (outcome.Exception is { } exception)
        {
            return $"{exception.GetType().Name}: {exception.Message}";
        }

        return $"status {(int?)outcome.Result?.StatusCode}";
    }
}