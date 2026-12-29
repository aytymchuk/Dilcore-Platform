namespace Dilcore.WebApp.Bff.Authentication;

internal static partial class LoggerExtensions
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Token refresh was rejected with status {StatusCode}.")]
    public static partial void LogTokenRefreshRejected(this ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Token refresh failed.")]
    public static partial void LogTokenRefreshError(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The identity provider could not be reached.")]
    public static partial void LogIdentityProviderUnreachable(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in is off: no Clerk client is configured.")]
    public static partial void LogSignInDisabled(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The API cannot be called: ApiSettings:BaseUrl is not set.")]
    public static partial void LogApiAddressMissing(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The API did not answer the wake-up request.")]
    public static partial void LogApiWarmUpError(this ILogger logger, Exception exception);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Attempt {Attempt} of {Attempts} of {Method} {Url} failed with {Failure}. " +
            "Trying again in {DelayMs} ms.")]
    public static partial void LogApiAttemptFailed(
        this ILogger logger,
        Exception? exception,
        int attempt,
        int attempts,
        HttpMethod? method,
        string? url,
        string failure,
        int delayMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Gave up on {Method} {Url} after {Attempts} attempts, the last failed with {Failure}.")]
    public static partial void LogApiRetriesExhausted(
        this ILogger logger,
        Exception? exception,
        HttpMethod? method,
        string? url,
        int attempts,
        string failure);
}