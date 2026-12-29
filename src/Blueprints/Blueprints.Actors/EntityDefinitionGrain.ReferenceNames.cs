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

        var nameError = FindRenameClash((_state.State.References[index], reference));
        if (nameError is not null)
        {
            return nameError;
        }

        return await SaveReferenceAsync(reference);
    }

    // A typed name must be free. A blank one is suggested the related entity's name, numbered when taken.
    private (EntityDefinitionGrainResult? Error, string? Name) ResolveReferenceName(
        AddEntityReferenceGrainCommand command)
    {
        if (command.Name is { } requested)
        {
            return CheckRequestedName(requested);
        }

        var suggested = command.RelatedEntityDisplayName ?? command.RelatedEntitySchemaName;
        return (null, _state.State.References.FindFreeName(suggested));
    }

    private (EntityDefinitionGrainResult? Error, string? Name) CheckRequestedName(string requested)
    {
        if (_state.State.References.CountNamed(requested) > 0)
        {
            return (NameTaken(requested), null);
        }

        return (null, requested);
    }

    // Only a name that changes is checked, so that sides saved with one name can still be edited.
    private EntityDefinitionGrainResult? FindRenameClash(
        params (EntityReferenceGrainDto Before, EntityReferenceGrainDto After)[] changes)
    {
        var proposed = _state.State.References.Select(Proposed).ToList();
        var clash = changes.Where(IsClash).Select(NameAfter).FirstOrDefault();

        return clash is null ? null : NameTaken(clash);

        EntityReferenceGrainDto Proposed(EntityReferenceGrainDto side) =>
            changes.FirstOrDefault(change => change.Before.SchemaName == side.SchemaName).After ?? side;

        bool IsClash((EntityReferenceGrainDto Before, EntityReferenceGrainDto After) change) =>
            RelationshipNameExtensions.IsSameName(change.Before.Name, change.After.Name) == false
            && proposed.CountNamed(change.After.Name) > 1;

        static string? NameAfter((EntityReferenceGrainDto Before, EntityReferenceGrainDto After) change) =>
            change.After.Name;
    }

    private EntityDefinitionGrainResult NameTaken(string name) => EntityDefinitionGrainResult.NameTaken(
        $"A relationship named '{name.Trim()}' already exists on entity '{_state.State.DisplayName}'.");
}