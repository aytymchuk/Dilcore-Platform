using Dilcore.WebApp.Bff.Constants;
using Polly;
using Polly.Retry;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>Decides whether an attempt is repeated, and notes when no repeat is left.</summary>
internal sealed class RetryHandling(RetryLog log)
{
    public ValueTask<bool> ShouldRetryAsync(RetryPredicateArguments<HttpResponseMessage> attempt)
    {
        var request = attempt.Context.GetRequestMessage();
        var canRepeat = request is not null && TransientFailures.CanRepeat(request);
        var isWorthRepeating = canRepeat && TransientFailures.IsPassing(attempt.Outcome);

        // Polly asks about the last attempt too, although none can follow it.
        var isLast = attempt.AttemptNumber == ProxyConstants.RetryAttempts;
        if (isWorthRepeating && isLast)
        {
            log.GaveUp(attempt);
        }

        return ValueTask.FromResult(isWorthRepeating);
    }
}