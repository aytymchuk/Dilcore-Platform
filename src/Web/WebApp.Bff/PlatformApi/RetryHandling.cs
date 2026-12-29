using Dilcore.WebApp.Bff.Constants;
using Polly;
using Polly.Retry;

namespace Dilcore.WebApp.Bff.PlatformApi;

/// <summary>Decides whether an attempt is repeated, and notes when no repeat is left.</summary>
internal sealed class RetryHandling(RetryLog log)
{
    public ValueTask<bool> ShouldRetryAsync(RetryPredicateArguments<HttpResponseMessage> attempt)
    {
        var request = attempt.Context.GetRequestMessage();
        var canRepeat = request is not null && TransientFailures.CanRepeat(request);
        var isWorthRepeating = canRepeat && TransientFailures.IsPassing(attempt.Outcome);

        // Polly asks about the last attempt too, although none can follow it.
        var isRepeated = isWorthRepeating && attempt.AttemptNumber < PlatformApiConstants.RetryAttempts;
        var endsInFailure = !isRepeated && TransientFailures.IsFailure(attempt.Outcome);
        var wasRetried = attempt.AttemptNumber > 0;
        var hasGivenUp = canRepeat && endsInFailure && (wasRetried || isWorthRepeating);
        if (hasGivenUp)
        {
            log.GaveUp(attempt);
        }

        return ValueTask.FromResult(isWorthRepeating);
    }
}