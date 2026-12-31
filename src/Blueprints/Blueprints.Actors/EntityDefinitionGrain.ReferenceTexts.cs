using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

/// <summary>Changes the names and descriptions of a self-relationship. Cross-entity updates go through <see cref="EntityRelationshipGrain"/>.</summary>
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

    private async Task<EntityDefinitionGrainResult> SaveReferenceAsync(EntityReferenceGrainDto reference)
    {
        Upsert(reference);
        _state.State.Free(reference.SchemaName);
        _state.State.TouchUpdatedAt(_timeProvider);
        await WriteOrReloadAsync();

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
        if (side.RelatedEntityDefinitionId == this.GetPrimaryKey())
        {
            return UpdateSelfReferenceAsync(command, side);
        }

        throw new InvalidOperationException(CrossEntityViaRelationshipGrainMessage);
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

        if (FindSelfRenameRefusal(command, side, counterpart) is { } refusal)
        {
            return refusal;
        }

        var (forward, reverse) = WithTexts(command, side, counterpart);
        Upsert(reverse);
        return await SaveReferenceAsync(forward);
    }

    private EntityDefinitionGrainResult? FindSelfRenameRefusal(
        UpdateEntityReferenceGrainCommand command,
        EntityReferenceGrainDto side,
        EntityReferenceGrainDto counterpart)
    {
        var (forward, reverse) = WithTexts(command, side, counterpart);
        if (FindRenameClash((side, forward), (counterpart, reverse)) is { } clash)
        {
            return RefuseSelfRename(clash, counterpart);
        }

        const string subject = ReferenceChainRefusals.ThisEntity;
        return ReferenceRenameValidator.FindChangedNameHolder(command.Chain, side, command.Name, subject)
            ?? ReferenceRenameValidator.FindChangedNameHolder(command.Chain, counterpart, command.ReverseName, subject)?.AsRelated();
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
}