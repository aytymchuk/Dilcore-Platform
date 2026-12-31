namespace Dilcore.Blueprints.Actors;

internal sealed record CreatedReverseSide(
    Guid OwnerId,
    string OwnerDisplayName,
    EntityReferenceGrainDto Side);