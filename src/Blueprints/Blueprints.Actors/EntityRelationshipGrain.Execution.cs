namespace Dilcore.Blueprints.Actors;

public partial class EntityRelationshipGrain
{
    private async Task<EntityDefinitionGrainResult> StartAndExecuteSagaAsync(PendingRelationshipChange pending)
    {
        await PersistInitialPendingAsync(pending);
        await RegisterRecoveryReminderOrClearAsync();

        _logger.LogRelationshipSagaStarted(
            pending.ChangeId, pending.Kind.ToString(), pending.SourceEntityId, pending.Steps.Count);

        return await ExecuteApplyPhaseAsync(pending, isDrain: false);
    }

    private async Task PersistInitialPendingAsync(PendingRelationshipChange pending)
    {
        _state.State.Pending = pending;
        try
        {
            await _state.WriteStateAsync();
        }
        catch (Exception)
        {
            _state.State.Pending = null;
            DeactivateOnIdle();
            throw;
        }
    }

    private async Task RegisterRecoveryReminderOrClearAsync()
    {
        try
        {
            await this.RegisterOrUpdateReminder(
                RecoveryReminderName, _options.ReminderDueTime, _options.ReminderPeriod);
        }
        catch (Exception)
        {
            await TryClearUnstartedPendingAsync();
            throw;
        }
    }

    private async Task TryClearUnstartedPendingAsync()
    {
        try
        {
            await _state.ClearStateAsync();
            _state.State.Pending = null;
        }
        catch (Exception)
        {
            MarkUnstartedPendingForRollback();
        }
    }

    private void MarkUnstartedPendingForRollback()
    {
        if (_state.State.Pending is { } pending)
        {
            pending.Phase = PendingChangePhase.RollingBack;
            pending.Steps.Clear();
            pending.EntityToCreate = null;
        }
    }

    private async Task<EntityDefinitionGrainResult> ExecuteApplyPhaseAsync(
        PendingRelationshipChange pending,
        bool isDrain)
    {
        var (failedIndex, outcome) = await ApplyStepsFromIndexAsync(pending, 0, null);
        if (outcome.IsSuccess)
        {
            return await CompleteApplySuccessAsync(pending, outcome.Result!);
        }

        return await HandleApplyFailureAsync(pending, failedIndex, outcome, isDrain);
    }

    private async Task<(int StepIndex, StepExecutionOutcome Outcome)> ApplyStepsFromIndexAsync(
        PendingRelationshipChange pending, int index, EntityDefinitionGrainResult? lastResult)
    {
        if (index >= pending.Steps.Count)
        {
            return await FinishApplyAfterStepsAsync(pending, lastResult);
        }

        var step = pending.Steps[index];
        var outcome = await RunStepWithRetriesAsync(pending, step.EntityId, isRollback: false, ApplyStepAsync);
        if (outcome.IsSuccess)
        {
            return await ApplyStepsFromIndexAsync(pending, index + 1, outcome.Result);
        }

        return (index, outcome);

        Task<EntityDefinitionGrainResult> ApplyStepAsync() => ExecuteApplyStepAsync(pending.Kind, step);
    }

    private async Task<(int StepIndex, StepExecutionOutcome Outcome)> FinishApplyAfterStepsAsync(
        PendingRelationshipChange pending,
        EntityDefinitionGrainResult? lastResult)
    {
        if (pending.Kind == PendingChangeKind.CreateEntity)
        {
            var outcome = await RunStepWithRetriesAsync(pending, pending.SourceEntityId, isRollback: false, CreateEntityStepAsync);
            return (pending.Steps.Count, outcome);
        }

        return (pending.Steps.Count, StepExecutionOutcome.Succeeded(lastResult!));

        Task<EntityDefinitionGrainResult> CreateEntityStepAsync() =>
            Entity(pending.SourceEntityId).ApplyCreateEntityAsync(pending.EntityToCreate!);
    }

    private Task<EntityDefinitionGrainResult> ExecuteApplyStepAsync(
        PendingChangeKind kind,
        PendingRelationshipStep step) =>
        kind switch
        {
            PendingChangeKind.Add => Entity(step.EntityId).ApplyAddReferenceAsync(step.After!),
            PendingChangeKind.CreateEntity => Entity(step.EntityId).ApplyAddReferenceAsync(step.After!),
            PendingChangeKind.Update => Entity(step.EntityId).ApplyUpdateReferenceAsync(step.After!),
            PendingChangeKind.Remove => Entity(step.EntityId).ApplyRemoveReferenceAsync(
                step.Before!.SchemaName, step.KeepNameFreeOnUndo),
            _ => throw new InvalidOperationException($"Unsupported pending change kind '{kind}'.")
        };

    private async Task<EntityDefinitionGrainResult> CompleteApplySuccessAsync(
        PendingRelationshipChange pending,
        EntityDefinitionGrainResult sourceResult)
    {
        await ClearPendingAndUnregisterAsync();

        if (pending.Kind == PendingChangeKind.Remove && sourceResult.Entity is { } entity && pending.RemovedReference is { } removed)
        {
            return EntityDefinitionGrainResult.Success(entity, removed);
        }

        return sourceResult;
    }

    private async Task<EntityDefinitionGrainResult> HandleApplyFailureAsync(
        PendingRelationshipChange pending,
        int failedIndex,
        StepExecutionOutcome outcome,
        bool isDrain)
    {
        if (outcome.Result is { } refusal)
        {
            return await HandlePermanentApplyRefusalAsync(pending, failedIndex, refusal);
        }

        return await HandleTransientApplyFailureAsync(pending, outcome, isDrain);
    }

    private async Task<EntityDefinitionGrainResult> HandleTransientApplyFailureAsync(
        PendingRelationshipChange pending,
        StepExecutionOutcome outcome,
        bool isDrain)
    {
        await TransitionToRollbackAsync(pending);
        await ExecuteRollbackPhaseAsync(pending);
        if (isDrain)
        {
            return new EntityDefinitionGrainResult { IsSuccess = true };
        }

        outcome.Failure!.Throw();
        return new EntityDefinitionGrainResult { IsSuccess = false };
    }

    private async Task<EntityDefinitionGrainResult> HandlePermanentApplyRefusalAsync(
        PendingRelationshipChange pending,
        int failedIndex,
        EntityDefinitionGrainResult refusal)
    {
        var failedEntityId = failedIndex < pending.Steps.Count
            ? pending.Steps[failedIndex].EntityId
            : pending.SourceEntityId;
        _logger.LogRelationshipSagaPermanentRefusal(
            pending.ChangeId, pending.Kind.ToString(), failedEntityId, refusal.ErrorCode, refusal.ErrorMessage);

        var mappedRefusal = MapApplyRefusal(pending, failedIndex, failedEntityId, refusal);
        TrimUnappliedStepsForRefusal(pending, failedIndex);
        await TransitionToRollbackAsync(pending);
        await ExecuteRollbackPhaseAsync(pending);

        return mappedRefusal;
    }

    private static void TrimUnappliedStepsForRefusal(PendingRelationshipChange pending, int failedIndex)
    {
        if (pending.Kind == PendingChangeKind.CreateEntity)
        {
            pending.EntityToCreate = null;
        }

        if (failedIndex < pending.Steps.Count)
        {
            pending.Steps.RemoveRange(failedIndex, pending.Steps.Count - failedIndex);
        }
    }

    private static EntityDefinitionGrainResult MapApplyRefusal(
        PendingRelationshipChange pending,
        int failedIndex,
        Guid failedEntityId,
        EntityDefinitionGrainResult refusal)
    {
        var isSourceStep = failedEntityId == pending.SourceEntityId && failedIndex == pending.Steps.Count - 1;
        if (isSourceStep || failedIndex >= pending.Steps.Count)
        {
            return refusal;
        }

        return MapRelatedApplyRefusal(pending.Kind, failedEntityId, refusal);
    }

    private static EntityDefinitionGrainResult MapRelatedApplyRefusal(
        PendingChangeKind kind,
        Guid targetEntityId,
        EntityDefinitionGrainResult refusal) =>
        kind switch
        {
            PendingChangeKind.Add => ReferenceSidePlanner.MapRemoteReverseRefusal(refusal),
            PendingChangeKind.Update => refusal.AsRelated(),
            PendingChangeKind.CreateEntity => ReferenceSidePlanner.DescribeReverseFailure(targetEntityId, refusal),
            _ => EntityDefinitionGrainResult.Validation(refusal.ErrorMessage ?? "Failed to apply relationship change.")
        };

    private async Task TransitionToRollbackAsync(PendingRelationshipChange pending)
    {
        pending.Phase = PendingChangePhase.RollingBack;
        await _state.WriteStateAsync();
    }
}