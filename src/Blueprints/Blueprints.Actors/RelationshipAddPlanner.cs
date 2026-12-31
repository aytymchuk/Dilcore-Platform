namespace Dilcore.Blueprints.Actors;

/// <summary>Validates and plans both sides of a cross-entity relationship add without mutating any grain.</summary>
internal static class RelationshipAddPlanner
{
    public static PlannedRelationshipChange Plan(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        AddEntityReferenceGrainCommand command)
    {
        var declaring = command.AsDeclaringSide();
        var sourceContext = ReferencePlanContext.FromDto(source);
        var (forwardError, forward) = ReferenceSidePlanner.PlanSide(sourceContext, declaring);
        if (forwardError is { } || forward is null)
        {
            return PlannedRelationshipChange.Failed(
                forwardError ?? EntityDefinitionGrainResult.Validation("Failed to create reference."));
        }

        return PlanReverseSide(source, target, declaring, forward);
    }

    private static PlannedRelationshipChange PlanReverseSide(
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
            return PlannedRelationshipChange.Failed(ReferenceSidePlanner.MapRemoteReverseRefusal(refusal));
        }

        return BuildAddSteps(source.Id, target.Id, forward, reverse);
    }

    private static PlannedRelationshipChange BuildAddSteps(
        Guid sourceId, Guid targetId, EntityReferenceGrainDto forward, EntityReferenceGrainDto reverse) =>
        PlannedRelationshipChange.Succeeded(
        [
            new PendingRelationshipStep { Kind = PendingStepKind.AddReference, EntityId = targetId, After = reverse },
            new PendingRelationshipStep { Kind = PendingStepKind.AddReference, EntityId = sourceId, After = forward with { ReverseSchemaName = reverse.SchemaName } }
        ]);
}