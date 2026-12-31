namespace Dilcore.Blueprints.Actors;

internal sealed record PlannedRelationshipUpdate(
    EntityDefinitionGrainResult? Error,
    EntityReferenceGrainDto? BeforeSource,
    EntityReferenceGrainDto? AfterSource,
    EntityReferenceGrainDto? BeforeTarget,
    EntityReferenceGrainDto? AfterTarget)
{
    public static PlannedRelationshipUpdate Failed(EntityDefinitionGrainResult error) =>
        new(error, null, null, null, null);

    public static PlannedRelationshipUpdate Succeeded(
        EntityReferenceGrainDto beforeSource,
        EntityReferenceGrainDto afterSource,
        EntityReferenceGrainDto beforeTarget,
        EntityReferenceGrainDto afterTarget) =>
        new(null, beforeSource, afterSource, beforeTarget, afterTarget);
}