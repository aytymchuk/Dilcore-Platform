using Microsoft.Extensions.Logging;

namespace Dilcore.Data.Core;

internal static partial class LoggerExtensions
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Record {RecordId} was saved, but its relationship field {Field} could not be read.")]
    public static partial void LogRecordLinkLeftOut(
        this ILogger logger, Exception? exception, Guid recordId, string field);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The grain of changed record {RecordId} could not be told to read it again.")]
    public static partial void LogRecordReloadFailure(this ILogger logger, Exception exception, Guid recordId);
}