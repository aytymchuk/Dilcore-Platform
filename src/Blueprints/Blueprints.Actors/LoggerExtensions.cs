using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Actors;

public static partial class LoggerExtensions
{
    // Grain Lifecycle
    [LoggerMessage(LogLevel.Debug, "EntityDefinitionGrain activating: {GrainId}")]
    public static partial void LogEntityDefinitionGrainActivating(this ILogger logger, Guid grainId);

    [LoggerMessage(LogLevel.Debug, "EntityDefinitionGrain deactivating: {GrainId}, Reason: {Reason}")]
    public static partial void LogEntityDefinitionGrainDeactivating(this ILogger logger, Guid grainId, string reason);

    // Entity Definition Operations
    [LoggerMessage(LogLevel.Information, "Entity definition created: {GrainId}, SchemaName: {SchemaName}")]
    public static partial void LogEntityDefinitionCreated(this ILogger logger, Guid grainId, string schemaName);

    [LoggerMessage(LogLevel.Information, "Entity definition updated: {GrainId}, SchemaName: {SchemaName}")]
    public static partial void LogEntityDefinitionUpdated(this ILogger logger, Guid grainId, string schemaName);

    [LoggerMessage(LogLevel.Warning, "Entity definition already exists: {GrainId}")]
    public static partial void LogEntityDefinitionAlreadyExists(this ILogger logger, Guid grainId);

    [LoggerMessage(LogLevel.Debug, "Entity definition not found: {GrainId}")]
    public static partial void LogEntityDefinitionNotFound(this ILogger logger, Guid grainId);

    [LoggerMessage(LogLevel.Warning, "ETag mismatch for entity definition {GrainId}: expected {CurrentETag}, got {IncomingETag}")]
    public static partial void LogEntityDefinitionETagMismatch(this ILogger logger, Guid grainId, long currentETag, long incomingETag);

    [LoggerMessage(LogLevel.Information, "Entity definition deleted: {GrainId}, SchemaName: {SchemaName}")]
    public static partial void LogEntityDefinitionDeleted(this ILogger logger, Guid grainId, string schemaName);

    [LoggerMessage(LogLevel.Information, "Entity definition reference added: {GrainId}, SchemaName: {SchemaName}")]
    public static partial void LogEntityDefinitionReferenceAdded(this ILogger logger, Guid grainId, string schemaName);

    [LoggerMessage(LogLevel.Information, "Entity definition reference removed: {GrainId}, SchemaName: {SchemaName}")]
    public static partial void LogEntityDefinitionReferenceRemoved(this ILogger logger, Guid grainId, string schemaName);

    [LoggerMessage(LogLevel.Warning, "Entity definition create failed while adding reverse references: SourceGrainId={GrainId}, SchemaName={SchemaName}, Error={ErrorMessage}")]
    public static partial void LogEntityDefinitionCreateReverseReferenceFailed(this ILogger logger, Guid grainId, string schemaName, string errorMessage);

    [LoggerMessage(LogLevel.Critical, "Entity definition reverse-reference compensation failed: SourceGrainId={SourceGrainId}, TargetGrainId={TargetGrainId}, ReverseSchemaName={ReverseSchemaName}")]
    public static partial void LogEntityDefinitionReverseReferenceCompensationFailed(
        this ILogger logger,
        Exception? ex,
        Guid sourceGrainId,
        Guid targetGrainId,
        string reverseSchemaName);

    [LoggerMessage(LogLevel.Critical, "Entity definition create compensation failed while rolling back staged state: GrainId={GrainId}, SchemaName={SchemaName}")]
    public static partial void LogEntityDefinitionCreateRollbackFailed(
        this ILogger logger,
        Exception? ex,
        Guid grainId,
        string schemaName);

    // Blueprint Definition Storage (generic)
    [LoggerMessage(LogLevel.Debug, "Reading {StateType} state: {Id}")]
    public static partial void LogReadingState(this ILogger logger, string stateType, Guid id);

    [LoggerMessage(LogLevel.Error, "Error reading {StateType} state: {Id}")]
    public static partial void LogReadStateError(this ILogger logger, Exception? ex, string stateType, Guid id);

    [LoggerMessage(LogLevel.Warning, "{StateType} not found for read: {Id}")]
    public static partial void LogStateNotFoundForRead(this ILogger logger, string stateType, Guid id);

    [LoggerMessage(LogLevel.Debug, "{StateType} state loaded: {Id}")]
    public static partial void LogStateLoaded(this ILogger logger, string stateType, Guid id);

    [LoggerMessage(LogLevel.Debug, "Writing {StateType} state: {Id}")]
    public static partial void LogWritingState(this ILogger logger, string stateType, Guid id);

    [LoggerMessage(LogLevel.Error, "Error writing {StateType} state: {Id}")]
    public static partial void LogWriteStateError(this ILogger logger, Exception? ex, string stateType, Guid id);

    [LoggerMessage(LogLevel.Debug, "{StateType} state written: {Id}")]
    public static partial void LogStateWritten(this ILogger logger, string stateType, Guid id);

    [LoggerMessage(LogLevel.Debug, "Clearing {StateType} state: {Id}")]
    public static partial void LogClearingState(this ILogger logger, string stateType, Guid id);

    [LoggerMessage(LogLevel.Error, "Error clearing {StateType} state: {Id}")]
    public static partial void LogClearStateError(this ILogger logger, Exception? ex, string stateType, Guid id);

    [LoggerMessage(LogLevel.Error, "Could not undo the change on the related entity of: {EntityDefinitionId}")]
    public static partial void LogEntityDefinitionUndoFailed(
        this ILogger logger,
        Exception ex,
        Guid entityDefinitionId);

    [LoggerMessage(LogLevel.Error, "Could not read the saved state again: {EntityDefinitionId}")]
    public static partial void LogEntityDefinitionReloadFailed(
        this ILogger logger,
        Exception ex,
        Guid entityDefinitionId);

    // Relationship Saga & Recovery
    [LoggerMessage(LogLevel.Information, "Relationship saga started: ChangeId={ChangeId}, Kind={Kind}, SourceEntityId={SourceEntityId}, StepCount={StepCount}")]
    public static partial void LogRelationshipSagaStarted(
        this ILogger logger,
        Guid changeId,
        string kind,
        Guid sourceEntityId,
        int stepCount);

    [LoggerMessage(LogLevel.Warning, "Relationship saga step failed transiently and will retry: ChangeId={ChangeId}, Kind={Kind}, Phase={Phase}, EntityId={EntityId}, Attempt={Attempt}")]
    public static partial void LogRelationshipSagaStepRetrying(
        this ILogger logger,
        Exception ex,
        Guid changeId,
        string kind,
        string phase,
        Guid entityId,
        int attempt);

    [LoggerMessage(LogLevel.Warning, "Relationship saga step returned permanent refusal and triggered rollback: ChangeId={ChangeId}, Kind={Kind}, EntityId={EntityId}, ErrorCode={ErrorCode}, Error={ErrorMessage}")]
    public static partial void LogRelationshipSagaPermanentRefusal(
        this ILogger logger,
        Guid changeId,
        string kind,
        Guid entityId,
        string? errorCode,
        string? errorMessage);

    [LoggerMessage(LogLevel.Warning, "Relationship saga rollback started: ChangeId={ChangeId}, Kind={Kind}, StepCount={StepCount}")]
    public static partial void LogRelationshipSagaRollbackStarted(
        this ILogger logger,
        Guid changeId,
        string kind,
        int stepCount);

    [LoggerMessage(LogLevel.Information, "Relationship saga rollback completed: ChangeId={ChangeId}, Kind={Kind}")]
    public static partial void LogRelationshipSagaRollbackCompleted(
        this ILogger logger,
        Guid changeId,
        string kind);

    [LoggerMessage(LogLevel.Error, "Relationship saga rollback failed and remains pending for reminder recovery: ChangeId={ChangeId}, Kind={Kind}, EntityId={EntityId}")]
    public static partial void LogRelationshipSagaRollbackFailed(
        this ILogger logger,
        Exception ex,
        Guid changeId,
        string kind,
        Guid entityId);

    [LoggerMessage(LogLevel.Warning, "Relationship saga rollback step returned permanent refusal and was skipped: ChangeId={ChangeId}, Kind={Kind}, EntityId={EntityId}, ErrorCode={ErrorCode}, Error={ErrorMessage}")]
    public static partial void LogRelationshipSagaRollbackRefusal(
        this ILogger logger,
        Guid changeId,
        string kind,
        Guid entityId,
        string? errorCode,
        string? errorMessage);

    [LoggerMessage(LogLevel.Information, "Draining pending relationship saga: ChangeId={ChangeId}, Kind={Kind}, Phase={Phase}")]
    public static partial void LogRelationshipSagaDraining(
        this ILogger logger,
        Guid changeId,
        string kind,
        string phase);

    [LoggerMessage(LogLevel.Information, "Relationship saga reminder recovery started: ChangeId={ChangeId}, Kind={Kind}, Phase={Phase}")]
    public static partial void LogRelationshipSagaReminderRecoveryStarted(
        this ILogger logger,
        Guid changeId,
        string kind,
        string phase);

    [LoggerMessage(LogLevel.Error, "Relationship saga reminder recovery failed and will retry on next tick: ChangeId={ChangeId}, Kind={Kind}, Phase={Phase}")]
    public static partial void LogRelationshipSagaReminderRecoveryFailed(
        this ILogger logger,
        Exception ex,
        Guid changeId,
        string kind,
        string phase);

    [LoggerMessage(LogLevel.Warning, "Could not unregister relationship recovery reminder after clearing pending state")]
    public static partial void LogRelationshipSagaReminderUnregisterFailed(
        this ILogger logger,
        Exception ex);
}