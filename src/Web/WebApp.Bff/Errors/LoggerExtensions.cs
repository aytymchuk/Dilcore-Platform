namespace Dilcore.WebApp.Bff.Errors;

internal static partial class LoggerExtensions
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The API failed with status {StatusCode} and code {Code}, trace {TraceId}: {Detail}")]
    public static partial void LogApiFailure(
        this ILogger logger,
        int statusCode,
        string code,
        string? traceId,
        string detail);
}