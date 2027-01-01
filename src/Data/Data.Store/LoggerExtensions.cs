using Microsoft.Extensions.Logging;

namespace Dilcore.Data.Store;

internal static partial class LoggerExtensions
{
    [LoggerMessage(LogLevel.Warning, "Duplicate record id {RecordId} rejected during insert")]
    public static partial void LogDuplicateRecordId(this ILogger logger, Guid recordId);

    [LoggerMessage(LogLevel.Error, "Record storage operation '{Operation}' failed for record {RecordId}")]
    public static partial void LogRecordStorageFailure(
        this ILogger logger,
        Exception? exception,
        string operation,
        Guid recordId);

    [LoggerMessage(LogLevel.Error, "Record storage query '{Operation}' failed")]
    public static partial void LogRecordQueryFailure(
        this ILogger logger,
        Exception? exception,
        string operation);
}