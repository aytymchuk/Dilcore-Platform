using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Core;

internal static partial class LoggerExtensions
{
    [LoggerMessage(LogLevel.Warning, "Saved entity definition {EntityDefinitionId} is returned without the related values: {Reason}")]
    public static partial void LogRelationshipsNotDescribed(
        this ILogger logger,
        Guid entityDefinitionId,
        string reason);

    [LoggerMessage(LogLevel.Error, "The model lock was not renewed while a change was running.")]
    public static partial void LogModelLockNotRenewed(this ILogger logger, Exception? exception);
}