namespace Dilcore.Blueprints.Actors;

/// <summary>
/// Saves a change that has already reached the related entity. When the save fails, the other side is put back
/// and this grain reads its saved state again, so that neither keeps a half-made change.
/// </summary>
public partial class EntityDefinitionGrain
{
    private async Task WriteOrUndoAsync(Func<Task> undoAsync)
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (Exception)
        {
            await TryUndoAsync(undoAsync);
            await ReloadStateAsync();
            throw;
        }
    }

    private async Task TryUndoAsync(Func<Task> undoAsync)
    {
        try
        {
            await undoAsync();
        }
        catch (Exception ex)
        {
            _logger.LogEntityDefinitionUndoFailed(ex, this.GetPrimaryKey());
        }
    }

    private async Task ReloadStateAsync()
    {
        try
        {
            await _state.ReadStateAsync();
        }
        catch (Exception ex)
        {
            _logger.LogEntityDefinitionReloadFailed(ex, this.GetPrimaryKey());
            DeactivateOnIdle();
        }
    }

    private Task KeepRelatedAsync() => Task.CompletedTask;

    private Task UndoCreateAsync()
    {
        var grainId = this.GetPrimaryKey();
        return Task.WhenAll(_state.State.References.Where(IsExternal).Select(RemoveOtherSideAsync));

        bool IsExternal(EntityReferenceGrainDto side) => side.RelatedEntityDefinitionId != grainId;
    }

    private Task UndoAddAsync(
        AddEntityReferenceGrainCommand command,
        EntityReferenceGrainDto reference,
        Guid grainId)
    {
        var changedOneSideOnly = command.SkipReverseReference || reference.RelatedEntityDefinitionId == grainId;
        if (changedOneSideOnly)
        {
            return Task.CompletedTask;
        }

        return RemoveOtherSideAsync(reference);
    }

    private Task RemoveOtherSideAsync(EntityReferenceGrainDto side)
    {
        if (side.ReverseSchemaName is { } schemaName)
        {
            return GetRelatedGrain(side.RelatedEntityDefinitionId).RemoveReferenceAsync(
                new RemoveEntityReferenceGrainCommand
                {
                    SchemaName = schemaName,
                    SkipReverseReference = true,
                    KeepsNameFree = true
                });
        }

        return Task.CompletedTask;
    }

    private Task RestoreCounterpartAsync(Guid targetId, EntityReferenceGrainDto? counterpart)
    {
        if (counterpart is { } side)
        {
            return GetRelatedGrain(targetId).RestoreReferenceAsync(side, freeRetiredName: true);
        }

        return Task.CompletedTask;
    }
}