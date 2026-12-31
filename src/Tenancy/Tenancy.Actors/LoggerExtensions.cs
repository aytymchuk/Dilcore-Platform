namespace Dilcore.Tenancy.Actors;

/// <summary>
/// LoggerMessage extension methods for Tenancy.Actors.
/// </summary>
public static partial class LoggerExtensions
{
    // Grain Lifecycle
    [LoggerMessage(LogLevel.Debug, "TenantGrain activating: {GrainKey}")]
    public static partial void LogTenantGrainActivating(this ILogger logger, string grainKey);

    [LoggerMessage(LogLevel.Debug, "TenantGrain deactivating: {GrainKey}, Reason: {Reason}")]
    public static partial void LogTenantGrainDeactivating(this ILogger logger, string grainKey, string reason);

    // Tenant Operations
    [LoggerMessage(LogLevel.Information, "Tenant created: {TenantName}, Name: {Name}")]
    public static partial void LogTenantCreated(this ILogger logger, string tenantName, string name);

    [LoggerMessage(LogLevel.Warning, "Tenant already exists: {TenantName}")]
    public static partial void LogTenantAlreadyExists(this ILogger logger, string tenantName);

    [LoggerMessage(LogLevel.Debug, "Tenant not found: {TenantName}")]
    public static partial void LogTenantNotFound(this ILogger logger, string tenantName);

    [LoggerMessage(LogLevel.Information, "Tenant {TenantName} added to user {UserId}")]
    public static partial void LogTenantAddedToUser(this ILogger logger, string tenantName, string userId);

    [LoggerMessage(LogLevel.Information, "Tenant {TenantName} reminder registered for user {UserId}")]
    public static partial void LogTenantReminderRegistered(this ILogger logger, string tenantName, string userId);

    [LoggerMessage(LogLevel.Information, "Tenant {TenantName} reminder received for user {UserId}")]
    public static partial void LogTenantReminderReceived(this ILogger logger, string tenantName, string userId);

    [LoggerMessage(LogLevel.Information, "Tenant {TenantName} reminder unregistered for user {UserId}. Access successfully granted.")]
    public static partial void LogTenantReminderUnregistered(this ILogger logger, string tenantName, string userId);

    [LoggerMessage(LogLevel.Error, "Error processing tenant {TenantName} reminder for user {UserId}")]
    public static partial void LogTenantReminderError(this ILogger logger, Exception ex, string tenantName, string userId);

    [LoggerMessage(LogLevel.Warning, "Tenant {TenantName} created without associated user context.")]
    public static partial void LogTenantCreatedWithoutUser(this ILogger logger, string tenantName);

    [LoggerMessage(LogLevel.Information, "Tenant updated: {TenantName}")]
    public static partial void LogTenantUpdated(this ILogger logger, string tenantName);

    [LoggerMessage(LogLevel.Warning, "Tenant {TenantName} storage identifier {StorageIdentifier} collided on attempt {Attempt}; retrying.")]
    public static partial void LogStorageIdentifierCollision(this ILogger logger, string tenantName, string storageIdentifier, int attempt);

    [LoggerMessage(LogLevel.Warning, "Tenant {TenantName} not updated: the change was based on an outdated version.")]
    public static partial void LogTenantUpdateOutdated(this ILogger logger, string tenantName);

    // Tenant Storage
    [LoggerMessage(LogLevel.Debug, "Reading state for tenant: {SystemName}")]
    public static partial void LogReadingTenantState(this ILogger logger, string systemName);

    [LoggerMessage(LogLevel.Error, "Error reading state for tenant {SystemName}")]
    public static partial void LogReadStateError(this ILogger logger, Exception? ex, string systemName);

    [LoggerMessage(LogLevel.Warning, "Tenant not found for read: {SystemName}")]
    public static partial void LogTenantNotFoundForRead(this ILogger logger, string systemName);

    [LoggerMessage(LogLevel.Debug, "Tenant state loaded: {SystemName}")]
    public static partial void LogTenantStateLoaded(this ILogger logger, string systemName);

    [LoggerMessage(LogLevel.Debug, "Writing state for tenant: {SystemName}")]
    public static partial void LogWritingTenantState(this ILogger logger, string systemName);

    [LoggerMessage(LogLevel.Error, "Error writing state for tenant {SystemName}")]
    public static partial void LogWriteStateError(this ILogger logger, Exception? ex, string systemName);

    [LoggerMessage(LogLevel.Debug, "Tenant state written: {SystemName}")]
    public static partial void LogTenantStateWritten(this ILogger logger, string systemName);

    [LoggerMessage(LogLevel.Debug, "Clearing state for tenant: {SystemName}")]
    public static partial void LogClearingTenantState(this ILogger logger, string systemName);
}