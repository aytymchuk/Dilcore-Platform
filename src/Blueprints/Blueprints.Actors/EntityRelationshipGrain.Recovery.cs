using System.Runtime.ExceptionServices;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;

namespace Dilcore.Blueprints.Actors;

public partial class EntityRelationshipGrain
{
    private async Task DrainPendingInternalAsync()
    {
        var pending = _state.State.Pending;
        if (pending is null)
        {
            return;
        }

        _logger.LogRelationshipSagaDraining(pending.ChangeId, pending.Kind.ToString(), pending.Phase.ToString());
        if (pending.Phase == PendingChangePhase.RollingBack)
        {
            await ExecuteRollbackPhaseAsync(pending);
            return;
        }

        await ExecuteApplyPhaseAsync(pending, isDrain: true);
    }

    private async Task ExecuteRollbackPhaseAsync(PendingRelationshipChange pending)
    {
        _logger.LogRelationshipSagaRollbackStarted(pending.ChangeId, pending.Kind.ToString(), pending.Steps.Count);

        await RollbackCreatedEntityIfNeededAsync(pending);
        await RollbackStepsFromIndexAsync(pending, pending.Steps.Count - 1);
        await ClearPendingAndUnregisterAsync();

        _logger.LogRelationshipSagaRollbackCompleted(pending.ChangeId, pending.Kind.ToString());
    }

    private async Task RollbackCreatedEntityIfNeededAsync(PendingRelationshipChange pending)
    {
        var shouldRollbackCreate = pending.Kind == PendingChangeKind.CreateEntity && pending.EntityToCreate is { };
        if (shouldRollbackCreate)
        {
            var outcome = await RunStepWithRetriesAsync(pending, pending.SourceEntityId, isRollback: true, RollbackCreateAsync);
            await HandleRollbackStepOutcomeAsync(pending, pending.SourceEntityId, outcome);
        }

        Task<EntityDefinitionGrainResult> RollbackCreateAsync() =>
            Entity(pending.SourceEntityId).ApplyRollbackCreateAsync();
    }

    private async Task RollbackStepsFromIndexAsync(PendingRelationshipChange pending, int index)
    {
        if (index < 0)
        {
            return;
        }

        var step = pending.Steps[index];
        var outcome = await RunStepWithRetriesAsync(pending, step.EntityId, isRollback: true, UndoStepAsync);
        await HandleRollbackStepOutcomeAsync(pending, step.EntityId, outcome);

        await RollbackStepsFromIndexAsync(pending, index - 1);

        Task<EntityDefinitionGrainResult> UndoStepAsync() => ExecuteRollbackStepAsync(pending.Kind, step);
    }

    private Task<EntityDefinitionGrainResult> ExecuteRollbackStepAsync(
        PendingChangeKind kind,
        PendingRelationshipStep step) =>
        kind switch
        {
            PendingChangeKind.Add => Entity(step.EntityId).ApplyRemoveReferenceAsync(
                step.After!.SchemaName, keepNameFree: true),
            PendingChangeKind.CreateEntity => Entity(step.EntityId).ApplyRemoveReferenceAsync(
                step.After!.SchemaName, keepNameFree: true),
            PendingChangeKind.Update => Entity(step.EntityId).RestoreReferenceAsync(
                step.Before!, freeRetiredName: false),
            PendingChangeKind.Remove => Entity(step.EntityId).RestoreReferenceAsync(
                step.Before!, freeRetiredName: true),
            _ => throw new InvalidOperationException($"Unsupported pending change kind '{kind}'.")
        };

    private async Task HandleRollbackStepOutcomeAsync(
        PendingRelationshipChange pending,
        Guid entityId,
        StepExecutionOutcome outcome)
    {
        if (outcome.IsSuccess)
        {
            return;
        }

        if (outcome.Result is { } refusal)
        {
            _logger.LogRelationshipSagaRollbackRefusal(
                pending.ChangeId, pending.Kind.ToString(), entityId, refusal.ErrorCode, refusal.ErrorMessage);
            return;
        }

        await PersistFailedRollbackAndRethrowAsync(pending, entityId, outcome.Failure!);
    }

    private async Task PersistFailedRollbackAndRethrowAsync(
        PendingRelationshipChange pending,
        Guid entityId,
        ExceptionDispatchInfo failure)
    {
        await TryPersistPendingStateAsync();
        _logger.LogRelationshipSagaRollbackFailed(
            failure.SourceException, pending.ChangeId, pending.Kind.ToString(), entityId);
        failure.Throw();
    }

    private async Task TryPersistPendingStateAsync()
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (Exception)
        {
            // Keep existing persisted rollback record intact for the next reminder tick.
        }
    }

    private Task<StepExecutionOutcome> RunStepWithRetriesAsync(
        PendingRelationshipChange pending,
        Guid entityId,
        bool isRollback,
        Func<Task<EntityDefinitionGrainResult>> action) =>
        AttemptStepAsync(pending, entityId, isRollback, action, 0);

    private async Task<StepExecutionOutcome> AttemptStepAsync(
        PendingRelationshipChange pending,
        Guid entityId,
        bool isRollback,
        Func<Task<EntityDefinitionGrainResult>> action,
        int retryNumber)
    {
        try
        {
            var result = await action();
            return result.IsSuccess
                ? StepExecutionOutcome.Succeeded(result)
                : StepExecutionOutcome.Refused(result);
        }
        catch (Exception ex)
        {
            return await HandleTransientStepFailureAsync(pending, entityId, isRollback, action, retryNumber, ex);
        }
    }

    private async Task<StepExecutionOutcome> HandleTransientStepFailureAsync(
        PendingRelationshipChange pending,
        Guid entityId,
        bool isRollback,
        Func<Task<EntityDefinitionGrainResult>> action,
        int retryNumber,
        Exception ex)
    {
        IncrementAttemptCount(pending, isRollback);
        if (retryNumber >= _options.MaxRetryAttempts)
        {
            return StepExecutionOutcome.Failed(ExceptionDispatchInfo.Capture(ex));
        }

        _logger.LogRelationshipSagaStepRetrying(
            ex, pending.ChangeId, pending.Kind.ToString(), pending.Phase.ToString(), entityId, retryNumber + 1);
        await DelayBeforeRetryAsync();
        return await AttemptStepAsync(pending, entityId, isRollback, action, retryNumber + 1);
    }

    private static void IncrementAttemptCount(PendingRelationshipChange pending, bool isRollback)
    {
        if (isRollback)
        {
            pending.RollbackAttempts++;
            return;
        }

        pending.ApplyAttempts++;
    }

    private Task DelayBeforeRetryAsync()
    {
        if (_options.RetryDelay > TimeSpan.Zero)
        {
            return Task.Delay(_options.RetryDelay);
        }

        return Task.CompletedTask;
    }

    private async Task ClearPendingAndUnregisterAsync()
    {
        await _state.ClearStateAsync();
        _state.State.Pending = null;
        await TryUnregisterRecoveryReminderAsync();
    }

    private async Task TryUnregisterRecoveryReminderAsync()
    {
        try
        {
            await UnregisterRecoveryReminderIfPresentAsync();
        }
        catch (Exception ex)
        {
            _logger.LogRelationshipSagaReminderUnregisterFailed(ex);
        }
    }

    private async Task UnregisterRecoveryReminderIfPresentAsync()
    {
        var reminder = await this.GetReminder(RecoveryReminderName);
        if (reminder is { })
        {
            await this.UnregisterReminder(reminder);
        }
    }

    private async Task RunReminderRecoveryAsync(PendingRelationshipChange pending)
    {
        var previousTenant = OrleansTenantContextAccessor.GetTenantContext();
        ApplyReminderTenantContext(pending);

        try
        {
            _logger.LogRelationshipSagaReminderRecoveryStarted(pending.ChangeId, pending.Kind.ToString(), pending.Phase.ToString());
            await DrainPendingInternalAsync();
        }
        catch (Exception ex)
        {
            _logger.LogRelationshipSagaReminderRecoveryFailed(ex, pending.ChangeId, pending.Kind.ToString(), pending.Phase.ToString());
        }
        finally
        {
            OrleansTenantContextAccessor.SetTenantContext(previousTenant);
        }
    }

    private static void ApplyReminderTenantContext(PendingRelationshipChange pending)
    {
        if (string.IsNullOrWhiteSpace(pending.TenantStorageIdentifier))
        {
            return;
        }

        var tenantContext = new TenantContext(pending.TenantId, pending.TenantName, pending.TenantStorageIdentifier);
        OrleansTenantContextAccessor.SetTenantContext(tenantContext);
    }
}