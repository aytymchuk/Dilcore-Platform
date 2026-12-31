namespace Dilcore.Blueprints.Actors;

[GenerateSerializer]
[Immutable]
public sealed record PendingRelationshipStep
{
    [Id(0)]
    public PendingStepKind Kind { get; init; }

    [Id(1)]
    public Guid EntityId { get; init; }

    [Id(2)]
    public EntityReferenceGrainDto? Before { get; init; }

    [Id(3)]
    public EntityReferenceGrainDto? After { get; init; }

    [Id(4)]
    public bool KeepNameFree { get; init; }

    [Id(5)]
    public PlannedEntityDefinitionGrainDto? EntityToCreate { get; init; }
}