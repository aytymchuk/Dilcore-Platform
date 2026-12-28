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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The API proxy is off: ApiSettings:BaseUrl is not set.")]
    public static partial void LogApiProxyDisabled(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The API did not answer the wake-up request.")]
    public static partial void LogApiWarmUpError(this ILogger logger, Exception exception);
}