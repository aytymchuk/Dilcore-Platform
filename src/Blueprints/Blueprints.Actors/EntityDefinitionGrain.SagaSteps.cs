using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

/// <summary>Single-entity, idempotent saga steps driven by <see cref="EntityRelationshipGrain"/>.</summary>
public partial class EntityDefinitionGrain
{
    public async Task<EntityDefinitionGrainResult> ApplyAddReferenceAsync(EntityReferenceGrainDto reference)
    {
        var isMissing = _state.State.IsCreated == false;
        if (isMissing)
        {
            return MissingEntityResult();
        }

        var existingIndex = _state.State.References.FindIndexBySchemaName(reference.SchemaName);
        if (existingIndex >= 0)
        {
            return ResolveExistingAddReference(_state.State.References[existingIndex], reference);
        }

        return await PersistNewSagaReferenceAsync(reference);
    }

    public async Task<EntityDefinitionGrainResult> ApplyUpdateReferenceAsync(EntityReferenceGrainDto reference)
    {
        var isMissing = _state.State.IsCreated == false;
        if (isMissing)
        {
            return MissingEntityResult();
        }

        var index = _state.State.References.FindIndexBySchemaName(reference.SchemaName);
        if (index < 0)
        {
            return EntityDefinitionGrainResult.Validation(MissingSideMessage);
        }

        return await ApplyUpdateToExistingReferenceAsync(_state.State.References[index], reference);
    }

    public async Task<EntityDefinitionGrainResult> ApplyRemoveReferenceAsync(string schemaName, bool keepNameFree)
    {
        var isMissing = _state.State.IsCreated == false;
        if (isMissing)
        {
            return new EntityDefinitionGrainResult { IsSuccess = true };
        }

        var index = _state.State.References.FindIndexBySchemaName(schemaName);
        if (index < 0)
        {
            return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
        }

        return await RemoveReferenceAtIndexAsync(index, keepNameFree);
    }

    public async Task<EntityDefinitionGrainResult> RestoreReferenceAsync(
        EntityReferenceGrainDto reference,
        bool freeRetiredName)
    {
        var isMissing = _state.State.IsCreated == false;
        if (isMissing)
        {
            return MissingEntityResult();
        }

        if (IsRestoredAlready(reference, freeRetiredName))
        {
            return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
        }

        return await PersistRestoredReferenceAsync(reference, freeRetiredName);
    }

    public async Task<EntityDefinitionGrainResult> ApplyCreateEntityAsync(PlannedEntityDefinitionGrainDto entity)
    {
        if (_state.State.IsCreated)
        {
            return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
        }

        StagePlannedEntity(entity);
        await WriteOrUndoAsync(ResetStagedCreateStateAsync);
        _logger.LogEntityDefinitionCreated(entity.Id, entity.SchemaName);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    public async Task<EntityDefinitionGrainResult> ApplyRollbackCreateAsync()
    {
        var isMissing = _state.State.IsCreated == false;
        if (isMissing)
        {
            return new EntityDefinitionGrainResult { IsSuccess = true };
        }

        await _state.ClearStateAsync();
        _state.State.IsCreated = false;
        DeactivateOnIdle();

        return new EntityDefinitionGrainResult { IsSuccess = true };
    }

    private EntityDefinitionGrainResult MissingEntityResult()
    {
        var grainId = this.GetPrimaryKey();
        _logger.LogEntityDefinitionNotFound(grainId);
        return EntityDefinitionGrainResult.NotFound($"Entity definition '{grainId}' does not exist.");
    }

    private EntityDefinitionGrainResult ResolveExistingAddReference(
        EntityReferenceGrainDto existing,
        EntityReferenceGrainDto incoming)
    {
        if (IsSamePlannedReference(existing, incoming))
        {
            return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
        }

        return EntityDefinitionGrainResult.SchemaNameTaken(
            $"Reference schema name '{incoming.SchemaName}' already exists on entity '{_state.State.DisplayName}'.");
    }

    private async Task<EntityDefinitionGrainResult> PersistNewSagaReferenceAsync(EntityReferenceGrainDto reference)
    {
        if (ValidateNewSagaReference(reference) is { } error)
        {
            return error;
        }

        _state.State.References.Add(reference);
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(KeepRelatedAsync);
        _logger.LogEntityDefinitionReferenceAdded(this.GetPrimaryKey(), reference.SchemaName);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private EntityDefinitionGrainResult? ValidateNewSagaReference(EntityReferenceGrainDto reference)
    {
        if (_state.State.References.Count >= EntityDefinitionLimits.MaxReferencesPerEntity)
        {
            return EntityDefinitionGrainResult.Validation(
                $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} relationships.");
        }

        if (_state.State.IsRetired(reference.SchemaName))
        {
            return EntityDefinitionGrainResult.RetiredSchemaName(
                $"Reference schema name '{reference.SchemaName}' was used by a removed relationship and cannot be used again.");
        }

        return ValidateUniqueSagaReferenceName(reference.Name);
    }

    private EntityDefinitionGrainResult? ValidateUniqueSagaReferenceName(string? name)
    {
        var hasName = string.IsNullOrWhiteSpace(name) == false;
        if (hasName && _state.State.References.CountNamed(name) > 0)
        {
            return NameTaken(name!);
        }

        return null;
    }

    private async Task<EntityDefinitionGrainResult> ApplyUpdateToExistingReferenceAsync(
        EntityReferenceGrainDto existing,
        EntityReferenceGrainDto incoming)
    {
        var isUnchanged = existing.Name == incoming.Name && existing.Description == incoming.Description;
        if (isUnchanged)
        {
            return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
        }

        var updated = existing with { Name = incoming.Name, Description = incoming.Description };
        if (FindRenameClash((existing, updated)) is { } clash)
        {
            return NameTaken(clash.Name!);
        }

        return await PersistUpdatedSagaReferenceAsync(updated);
    }

    private async Task<EntityDefinitionGrainResult> PersistUpdatedSagaReferenceAsync(EntityReferenceGrainDto updated)
    {
        Upsert(updated);
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(KeepRelatedAsync);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private async Task<EntityDefinitionGrainResult> RemoveReferenceAtIndexAsync(int index, bool keepNameFree)
    {
        var removed = _state.State.References[index];
        _state.State.References.RemoveAt(index);
        RetireSagaReferenceIfRequested(removed.SchemaName, keepNameFree);
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(KeepRelatedAsync);
        _logger.LogEntityDefinitionReferenceRemoved(this.GetPrimaryKey(), removed.SchemaName);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto(), removed);
    }

    private void RetireSagaReferenceIfRequested(string schemaName, bool keepNameFree)
    {
        if (keepNameFree)
        {
            return;
        }

        _state.State.Retire(schemaName);
    }

    private bool IsRestoredAlready(EntityReferenceGrainDto reference, bool freeRetiredName)
    {
        var index = _state.State.References.FindIndexBySchemaName(reference.SchemaName);
        if (index < 0)
        {
            return false;
        }

        var existing = _state.State.References[index];
        var needsFree = freeRetiredName && _state.State.IsRetired(reference.SchemaName);
        return existing.Name == reference.Name
            && existing.Description == reference.Description
            && needsFree == false;
    }

    private async Task<EntityDefinitionGrainResult> PersistRestoredReferenceAsync(
        EntityReferenceGrainDto reference,
        bool freeRetiredName)
    {
        if (HasOtherReferenceNamed(reference))
        {
            return NameTaken(reference.Name!);
        }

        Upsert(reference);
        FreeRetiredSagaReferenceIfRequested(reference.SchemaName, freeRetiredName);
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(KeepRelatedAsync);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private bool HasOtherReferenceNamed(EntityReferenceGrainDto reference)
    {
        if (string.IsNullOrWhiteSpace(reference.Name))
        {
            return false;
        }

        return _state.State.References.Any(IsOtherWithSameName);

        bool IsOtherWithSameName(EntityReferenceGrainDto other) =>
            string.Equals(other.SchemaName, reference.SchemaName, StringComparison.OrdinalIgnoreCase) == false
            && RelationshipNameExtensions.IsSameName(other.Name, reference.Name);
    }

    private void FreeRetiredSagaReferenceIfRequested(string schemaName, bool freeRetiredName)
    {
        if (freeRetiredName)
        {
            _state.State.Free(schemaName);
        }
    }

    private void StagePlannedEntity(PlannedEntityDefinitionGrainDto planned)
    {
        _state.State.Id = planned.Id;
        _state.State.SchemaName = planned.SchemaName;
        _state.State.DisplayName = planned.DisplayName;
        _state.State.Description = planned.Description;
        _state.State.IsAbstract = planned.IsAbstract;
        _state.State.ExtendsEntityId = planned.ExtendsEntityId;
        _state.State.Fields = planned.Fields.ToList();
        _state.State.References = planned.References.ToList();
        _state.State.Tags = planned.Tags.ToList();
        _state.State.CreatedAt = planned.CreatedAtUtc;
        _state.State.UpdatedAt = planned.CreatedAtUtc;
        _state.State.IsCreated = true;
    }

    private Task ResetStagedCreateStateAsync()
    {
        _state.State = new EntityDefinitionState();
        return Task.CompletedTask;
    }

    private static bool IsSamePlannedReference(EntityReferenceGrainDto existing, EntityReferenceGrainDto incoming)
    {
        var sameTarget = existing.RelatedEntityDefinitionId == incoming.RelatedEntityDefinitionId;
        var sameReverse = string.IsNullOrWhiteSpace(existing.ReverseSchemaName) == false
            && string.Equals(existing.ReverseSchemaName, incoming.ReverseSchemaName, StringComparison.OrdinalIgnoreCase);
        var sameRelationship = existing.RelationshipId.HasValue
            && incoming.RelationshipId.HasValue
            && existing.RelationshipId == incoming.RelationshipId;

        return sameTarget && (sameReverse || sameRelationship);
    }
}