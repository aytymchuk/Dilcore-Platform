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
        }
    }

    private async Task<EntityDefinitionGrainResult> ExecuteApplyPhaseAsync(
        PendingRelationshipChange pending,
        bool isDrain)
    {
        var (failedIndex, outcome) = await ApplyAllStepsAsync(pending);
        if (outcome.IsSuccess)
        {
            return await CompleteApplySuccessAsync(pending, outcome.Result!);
        }

        return await HandleApplyFailureAsync(pending, failedIndex, outcome, isDrain);
    }

    private async Task<(int StepIndex, StepExecutionOutcome Outcome)> ApplyAllStepsAsync(
        PendingRelationshipChange pending)
    {
        var index = 0;
        EntityDefinitionGrainResult? lastResult = null;
        var hasFailed = false;
        StepExecutionOutcome? failure = null;

        while (index < pending.Steps.Count && hasFailed == false)
        {
            var outcome = await ApplySingleStepAsync(pending, pending.Steps[index]);
            (index, lastResult, hasFailed, failure) = AdvanceApplyCursor(index, lastResult, outcome);
        }

        return failure is { }
            ? (index, failure)
            : (pending.Steps.Count, StepExecutionOutcome.Succeeded(lastResult!));
    }

    private Task<StepExecutionOutcome> ApplySingleStepAsync(
        PendingRelationshipChange pending,
        PendingRelationshipStep step)
    {
        return RunStepWithRetriesAsync(pending, step.EntityId, isRollback: false, ApplyStepAsync);

        Task<EntityDefinitionGrainResult> ApplyStepAsync() => ExecuteApplyStepAsync(step);
    }

    private static (int Index, EntityDefinitionGrainResult? Last, bool HasFailed, StepExecutionOutcome? Failure)
        AdvanceApplyCursor(int index, EntityDefinitionGrainResult? lastResult, StepExecutionOutcome outcome)
    {
        if (outcome.IsSuccess)
        {
            return (index + 1, outcome.Result, false, null);
        }

        return (index, lastResult, true, outcome);
    }

    private Task<EntityDefinitionGrainResult> ExecuteApplyStepAsync(PendingRelationshipStep step) =>
        step.Kind switch
        {
            PendingStepKind.AddReference => Entity(step.EntityId).ApplyAddReferenceAsync(step.After!),
            PendingStepKind.UpdateReference => Entity(step.EntityId).ApplyUpdateReferenceAsync(step.After!),
            PendingStepKind.RemoveReference => Entity(step.EntityId).ApplyRemoveReferenceAsync(
                step.Before!.SchemaName, step.KeepNameFree),
            PendingStepKind.CreateEntity => Entity(step.EntityId).ApplyCreateEntityAsync(step.EntityToCreate!),
            _ => throw new InvalidOperationException($"Unsupported pending step kind '{step.Kind}'.")
        };

    private async Task<EntityDefinitionGrainResult> CompleteApplySuccessAsync(
        PendingRelationshipChange pending,
        EntityDefinitionGrainResult sourceResult)
    {
        await ClearPendingAndUnregisterAsync();

        var removed = pending.Kind == PendingStepKind.RemoveReference
            ? pending.Steps.LastOrDefault()?.Before
            : null;
        if (removed is { } && sourceResult.Entity is { } entity)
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
        if (isSourceStep)
        {
            return refusal;
        }

        return MapRelatedApplyRefusal(pending.Kind, failedEntityId, refusal);
    }

    private static EntityDefinitionGrainResult MapRelatedApplyRefusal(
        PendingStepKind kind,
        Guid targetEntityId,
        EntityDefinitionGrainResult refusal) =>
        kind switch
        {
            PendingStepKind.AddReference => ReferenceSidePlanner.MapRemoteReverseRefusal(refusal),
            PendingStepKind.UpdateReference => refusal.AsRelated(),
            PendingStepKind.CreateEntity => ReferenceSidePlanner.DescribeReverseFailure(targetEntityId, refusal),
            _ => EntityDefinitionGrainResult.Validation(refusal.ErrorMessage ?? "Failed to apply relationship change.")
        };

    private async Task TransitionToRollbackAsync(PendingRelationshipChange pending)
    {
        pending.Phase = PendingChangePhase.RollingBack;
        try
        {
            await RunStorageWithRetriesAsync(_state.WriteStateAsync);
        }
        catch (Exception)
        {
            DeactivateOnIdle();
            throw;
        }
    }
}