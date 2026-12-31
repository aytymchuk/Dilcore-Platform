namespace Dilcore.Blueprints.Actors;

internal sealed record PlannedRelationshipCreate(
    EntityDefinitionGrainResult? Error,
    List<PendingRelationshipStep> Steps)
{
    public static PlannedRelationshipCreate Failed(EntityDefinitionGrainResult error) =>
        new(error, []);

    public static PlannedRelationshipCreate Succeeded(List<PendingRelationshipStep> steps) =>
        new(null, steps);
}