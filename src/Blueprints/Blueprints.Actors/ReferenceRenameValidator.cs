namespace Dilcore.Blueprints.Actors;

/// <summary>Pure validation rules for renaming relationship sides within an entity and along its chain.</summary>
internal static class ReferenceRenameValidator
{
    public static EntityReferenceGrainDto? FindRenameClash(
        IReadOnlyCollection<EntityReferenceGrainDto> existingReferences,
        params (EntityReferenceGrainDto Before, EntityReferenceGrainDto After)[] changes)
    {
        var proposed = existingReferences.Select(Proposed).ToList();
        return changes.Where(IsClash).Select(SideAfter).FirstOrDefault();

        EntityReferenceGrainDto Proposed(EntityReferenceGrainDto side) =>
            changes.FirstOrDefault(change => change.Before.SchemaName == side.SchemaName).After ?? side;

        bool IsClash((EntityReferenceGrainDto Before, EntityReferenceGrainDto After) change) =>
            RelationshipNameExtensions.IsSameName(change.Before.Name, change.After.Name) == false
            && proposed.CountNamed(change.After.Name) > 1;

        static EntityReferenceGrainDto SideAfter((EntityReferenceGrainDto Before, EntityReferenceGrainDto After) change) =>
            change.After;
    }

    public static EntityDefinitionGrainResult? FindChangedNameHolder(
        ReferenceChain chain,
        EntityReferenceGrainDto before,
        string? after,
        string subject)
    {
        var isKept = RelationshipNameExtensions.IsSameName(before.Name, after);
        if (isKept)
        {
            return null;
        }

        var holder = chain.FindByName(after);
        return holder is null ? null : ReferenceChainRefusals.Name(holder, subject);
    }
}