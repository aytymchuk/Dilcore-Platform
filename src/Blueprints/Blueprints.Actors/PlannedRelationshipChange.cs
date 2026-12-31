namespace Dilcore.Blueprints.Actors;

internal sealed record PlannedRelationshipChange(
    EntityDefinitionGrainResult? Error,
    List<PendingRelationshipStep> Steps)
{
    public static PlannedRelationshipChange Failed(EntityDefinitionGrainResult error) =>
        new(error, []);

    public static PlannedRelationshipChange Succeeded(List<PendingRelationshipStep> steps) =>
        new(null, steps);
}