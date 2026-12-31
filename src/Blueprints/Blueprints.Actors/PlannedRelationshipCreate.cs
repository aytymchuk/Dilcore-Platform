namespace Dilcore.Blueprints.Actors;

internal sealed record PlannedRelationshipCreate(
    EntityDefinitionGrainResult? Error,
    PlannedEntityDefinitionGrainDto? Entity,
    List<PendingRelationshipStep> Steps)
{
    public static PlannedRelationshipCreate Failed(EntityDefinitionGrainResult error) =>
        new(error, null, []);

    public static PlannedRelationshipCreate Succeeded(
        PlannedEntityDefinitionGrainDto entity,
        List<PendingRelationshipStep> steps) =>
        new(null, entity, steps);
}