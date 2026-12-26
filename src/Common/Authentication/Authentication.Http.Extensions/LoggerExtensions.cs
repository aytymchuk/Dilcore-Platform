namespace Dilcore.Authentication.Http.Extensions;

internal static partial class LoggerExtensions
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Debug,
        Message = "User resolved by provider '{ProviderName}': UserId={UserId}")]
    public static partial void LogUserResolved(this ILogger logger, string providerName, string? userId);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Warning,
        Message = "No user could be resolved from any registered provider")]
    public static partial void LogNoUserResolved(this ILogger logger);

    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Warning,
        Message = "Authentication failed for {Path}: {ErrorMessage}")]
    public static partial void LogAuthenticationFailed(
        this ILogger logger,
        Exception exception,
        string path,
        string errorMessage);

    [LoggerMessage(
        EventId = 3002,
        Level = LogLevel.Warning,
        Message = "Authentication challenge for {Path}: Error={Error}, Description={Description}")]
    public static partial void LogAuthenticationChallenge(
        this ILogger logger,
        string path,
        string error,
        string description);
}
