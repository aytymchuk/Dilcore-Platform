namespace Dilcore.Blueprints.Actors;

/// <summary>Keeps relationship names unique within this entity.</summary>
public partial class EntityDefinitionGrain
{
    public async Task<EntityDefinitionGrainResult> RenameReferenceAsync(EntityReferenceGrainDto reference)
    {
        var index = _state.State.References.FindIndexBySchemaName(reference.SchemaName);
        if (index < 0)
        {
            return EntityDefinitionGrainResult.Validation(MissingSideMessage);
        }

        var clash = FindRenameClash((_state.State.References[index], reference));
        if (clash is not null)
        {
            return NameTaken(clash.Name!);
        }

        return await SaveReferenceAsync(reference);
    }

    // A typed name must be free. A blank one is suggested the related entity's name, numbered when taken.
    private (EntityDefinitionGrainResult? Error, string? Name) ResolveReferenceName(
        AddEntityReferenceGrainCommand command)
    {
        if (command.Name is { } requested)
        {
            return CheckRequestedName(requested, command);
        }

        var suggested = command.RelatedEntityDisplayName ?? command.RelatedEntitySchemaName;
        return (null, _state.State.References.FindFreeName(suggested, command.Chain));
    }

    private (EntityDefinitionGrainResult? Error, string? Name) CheckRequestedName(
        string requested, AddEntityReferenceGrainCommand command)
    {
        if (_state.State.References.CountNamed(requested) > 0)
        {
            return (NameTaken(requested), null);
        }

        if (command.Chain.FindByName(requested) is { } holder)
        {
            return (ReferenceChainRefusals.Name(holder, DescribeSubject(command)), null);
        }

        return (null, requested);
    }

    // The other side of a relationship is added to another entity, so "this entity" would mean the wrong one.
    private string DescribeSubject(AddEntityReferenceGrainCommand command)
    {
        var isOtherEntity = command.SkipReverseReference
            && command.RelatedEntityDefinitionId != this.GetPrimaryKey();
        return isOtherEntity ? $"\"{_state.State.DisplayName}\"" : ReferenceChainRefusals.ThisEntity;
    }

    // Only a name that changes is checked, so that sides saved with one name can still be edited.
    // Answers the first side whose new name is taken.
    private EntityReferenceGrainDto? FindRenameClash(
        params (EntityReferenceGrainDto Before, EntityReferenceGrainDto After)[] changes)
    {
        var proposed = _state.State.References.Select(Proposed).ToList();
        return changes.Where(IsClash).Select(SideAfter).FirstOrDefault();

        EntityReferenceGrainDto Proposed(EntityReferenceGrainDto side) =>
            changes.FirstOrDefault(change => change.Before.SchemaName == side.SchemaName).After ?? side;

        bool IsClash((EntityReferenceGrainDto Before, EntityReferenceGrainDto After) change) =>
            RelationshipNameExtensions.IsSameName(change.Before.Name, change.After.Name) == false
            && proposed.CountNamed(change.After.Name) > 1;

        static EntityReferenceGrainDto SideAfter((EntityReferenceGrainDto Before, EntityReferenceGrainDto After) change) =>
            change.After;
    }

    private EntityDefinitionGrainResult NameTaken(string name) => EntityDefinitionGrainResult.NameTaken(
        $"A relationship named '{name.Trim()}' already exists on entity '{_state.State.DisplayName}'.");
}