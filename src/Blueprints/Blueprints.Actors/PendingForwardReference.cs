namespace Dilcore.Blueprints.Actors;

internal sealed record PendingForwardReference(
    int ParameterIndex,
    int SourceReferenceIndex,
    EntityReferenceGrainParameter Parameter);