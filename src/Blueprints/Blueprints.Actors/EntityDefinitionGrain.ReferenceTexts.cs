using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

/// <summary>Changes the names and descriptions of a relationship. Schema names and the rule stay as they are.</summary>
public partial class EntityDefinitionGrain
{
    private const string MissingSideMessage = "The other side of this relationship is missing.";

    public async Task<EntityDefinitionGrainResult> UpdateReferenceAsync(UpdateEntityReferenceGrainCommand command)
    {
        var preconditionError = ValidateVersion(command.ETag, this.GetPrimaryKey());
        if (preconditionError is not null)
        {
            return preconditionError;
        }

        return await UpdateExistingReferenceAsync(command);
    }

    public async Task<EntityDefinitionGrainResult> PutReferenceAsync(EntityReferenceGrainDto reference)
    {
        if (_state.State.IsCreated)
        {
            return await SaveReferenceAsync(reference);
        }

        return EntityDefinitionGrainResult.NotFound($"Entity definition '{this.GetPrimaryKey()}' does not exist.");
    }

    private async Task<EntityDefinitionGrainResult> SaveReferenceAsync(EntityReferenceGrainDto reference)
    {
        Upsert(reference);
        _state.State.Free(reference.SchemaName);
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(KeepRelatedAsync);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());
    }

    private void Upsert(EntityReferenceGrainDto reference)
    {
        var index = _state.State.References.FindIndexBySchemaName(reference.SchemaName);
        if (index < 0)
        {
            _state.State.References.Add(reference);
            return;
        }

        _state.State.References[index] = reference;
    }

    private Task<EntityDefinitionGrainResult> UpdateExistingReferenceAsync(UpdateEntityReferenceGrainCommand command)
    {
        var index = _state.State.References.FindIndexBySchemaName(command.SchemaName);
        if (index < 0)
        {
            return Task.FromResult(EntityDefinitionGrainResult.NotFound(
                $"Reference with schema name '{command.SchemaName}' does not exist on this entity."));
        }

        var side = _state.State.References[index];
        return side.RelatedEntityDefinitionId == this.GetPrimaryKey()
            ? UpdateSelfReferenceAsync(command, side)
            : UpdateRelatedReferenceAsync(command, side);
    }

    // Both entries live in this grain, so one save changes them together.
    private async Task<EntityDefinitionGrainResult> UpdateSelfReferenceAsync(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side)
    {
        var counterpart = _state.State.References.FindCounterpart(side, this.GetPrimaryKey(), _state.State.SchemaName);
        if (counterpart is null)
        {
            return EntityDefinitionGrainResult.Validation(MissingSideMessage);
        }

        var (forward, reverse) = WithTexts(command, side, counterpart);
        var clash = FindRenameClash((side, forward), (counterpart, reverse));
        if (clash is not null)
        {
            return RefuseSelfRename(clash, counterpart);
        }

        Upsert(reverse);
        return await SaveReferenceAsync(forward);
    }

    private EntityDefinitionGrainResult RefuseSelfRename(
        EntityReferenceGrainDto clash,
        EntityReferenceGrainDto counterpart)
    {
        var refusal = NameTaken(clash.Name!);
        var isCounterpart = clash.SchemaName == counterpart.SchemaName;
        if (isCounterpart)
        {
            return refusal.AsRelated();
        }

        return refusal;
    }

    private static (EntityReferenceGrainDto Forward, EntityReferenceGrainDto Reverse) WithTexts(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart) =>
        (side with { Name = command.Name, Description = command.Description },
            counterpart with { Name = command.ReverseName, Description = command.ReverseDescription });

    private async Task<EntityDefinitionGrainResult> UpdateRelatedReferenceAsync(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side)
    {
        var target = GetRelatedGrain(side.RelatedEntityDefinitionId);
        var related = await target.GetAsync();
        var counterpart = related?.References.FindCounterpart(side, this.GetPrimaryKey(), _state.State.SchemaName);
        if (counterpart is null)
        {
            return EntityDefinitionGrainResult.Validation(MissingSideMessage);
        }

        var clash = FindRenameClash((side, side with { Name = command.Name }));
        if (clash is not null)
        {
            return NameTaken(clash.Name!);
        }

        return await SaveBothSidesAsync(command, side, counterpart);
    }

    private async Task<EntityDefinitionGrainResult> SaveBothSidesAsync(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart)
    {
        var reverse = counterpart with { Name = command.ReverseName, Description = command.ReverseDescription };
        var reverseResult = await GetRelatedGrain(side.RelatedEntityDefinitionId).RenameReferenceAsync(reverse);
        if (reverseResult.IsSuccess)
        {
            return await SaveOwnSideAsync(command, side, counterpart);
        }

        return reverseResult.AsRelated();
    }

    private async Task<EntityDefinitionGrainResult> SaveOwnSideAsync(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart)
    {
        Upsert(side with { Name = command.Name, Description = command.Description });
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrUndoAsync(UndoAsync);

        return EntityDefinitionGrainResult.Success(_state.State.ToGrainDto());

        Task UndoAsync() => RestoreCounterpartAsync(side.RelatedEntityDefinitionId, counterpart);
    }
}