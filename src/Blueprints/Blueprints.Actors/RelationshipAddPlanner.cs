namespace Dilcore.Blueprints.Actors;

/// <summary>Validates and plans both sides of a cross-entity relationship add without mutating any grain.</summary>
internal static class RelationshipAddPlanner
{
    public static PlannedRelationshipAdd Plan(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        AddEntityReferenceGrainCommand command)
    {
        var declaring = command.AsDeclaringSide();
        var sourceContext = ReferencePlanContext.FromDto(source);
        var (forwardError, forward) = ReferenceSidePlanner.PlanSide(sourceContext, declaring);
        if (forwardError is { } || forward is null)
        {
            return PlannedRelationshipAdd.Failed(
                forwardError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."));
        }

        return PlanReverseSide(source, target, declaring, forward);
    }

    private static PlannedRelationshipAdd PlanReverseSide(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        AddEntityReferenceGrainCommand declaring,
        EntityReferenceGrainDto forward)
    {
        var reverseChain = declaring.RelatedChain.Including(source.Id, source.DisplayName, forward);
        var reverseCommand = ReferenceSidePlanner.ToReverseCommand(
            forward, source.SchemaName, source.DisplayName, source.Id, declaring.ReverseSide(), reverseChain);
        var targetContext = ReferencePlanContext.FromDto(target);
        var (reverseError, reverse) = ReferenceSidePlanner.PlanSide(targetContext, reverseCommand);
        if (reverseError is { } || reverse is null)
        {
            var refusal = reverseError ?? EntityDefinitionGrainResult.Validation("Failed to add reverse reference.");
            return PlannedRelationshipAdd.Failed(ReferenceSidePlanner.MapRemoteReverseRefusal(refusal));
        }

        return PlannedRelationshipAdd.Succeeded(forward with { ReverseSchemaName = reverse.SchemaName }, reverse);
    }
}