using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Store;

internal static partial class LoggerExtensions
{
    [LoggerMessage(LogLevel.Error, "Failed to create Blueprints indexes for tenant {StorageIdentifier}")]
    public static partial void LogBlueprintsIndexCreationFailed(
        this ILogger logger,
        Exception exception,
        string storageIdentifier);
}
