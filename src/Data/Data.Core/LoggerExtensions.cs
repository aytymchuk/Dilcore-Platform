using Microsoft.Extensions.Logging;

namespace Dilcore.Data.Core;

internal static partial class LoggerExtensions
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Record {RecordId} was created, but its relationship field {Field} could not be read.")]
    public static partial void LogRecordLinkLeftOut(this ILogger logger, Guid recordId, string field);
}