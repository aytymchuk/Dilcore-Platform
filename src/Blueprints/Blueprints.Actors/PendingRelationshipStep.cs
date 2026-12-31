namespace Dilcore.Blueprints.Actors;

[GenerateSerializer]
[Immutable]
public sealed record PendingRelationshipStep
{
    [Id(0)]
    public Guid EntityId { get; init; }

    [Id(1)]
    public EntityReferenceGrainDto? Before { get; init; }

    [Id(2)]
    public EntityReferenceGrainDto? After { get; init; }

    [Id(3)]
    public bool KeepNameFreeOnUndo { get; init; }
}