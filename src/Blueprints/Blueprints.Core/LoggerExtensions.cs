using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Core;

internal static partial class LoggerExtensions
{
    [LoggerMessage(LogLevel.Warning, "Saved entity definition {EntityDefinitionId} is returned without the related values: {Reason}")]
    public static partial void LogRelationshipsNotDescribed(
        this ILogger logger,
        Guid entityDefinitionId,
        string reason);

    [LoggerMessage(LogLevel.Warning, "The relationships of the bases of entity definition {EntityDefinitionId} are not described: {Reason}")]
    public static partial void LogBaseRelationshipsNotDescribed(
        this ILogger logger,
        Guid entityDefinitionId,
        string reason);

    [LoggerMessage(LogLevel.Warning, "Saved entity definition {EntityDefinitionId} is returned without the entities based on it: {Reason}")]
    public static partial void LogDerivedEntitiesNotRead(
        this ILogger logger,
        Guid entityDefinitionId,
        string reason);

    [LoggerMessage(LogLevel.Warning, "Entity definitions are listed without the entities based on them: {Reason}")]
    public static partial void LogListedDerivedEntitiesNotRead(this ILogger logger, string reason);

    [LoggerMessage(LogLevel.Error, "The model lock was not renewed while a change was running.")]
    public static partial void LogModelLockNotRenewed(this ILogger logger, Exception? exception);
}