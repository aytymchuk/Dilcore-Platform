namespace Dilcore.Blueprints.Actors;

internal sealed record PlannedRelationshipAdd(
    EntityDefinitionGrainResult? Error,
    EntityReferenceGrainDto? Forward,
    EntityReferenceGrainDto? Reverse)
{
    public static PlannedRelationshipAdd Failed(EntityDefinitionGrainResult error) =>
        new(error, null, null);

    public static PlannedRelationshipAdd Succeeded(
        EntityReferenceGrainDto forward,
        EntityReferenceGrainDto reverse) =>
        new(null, forward, reverse);
}