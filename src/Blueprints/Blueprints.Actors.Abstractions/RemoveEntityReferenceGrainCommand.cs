namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
public sealed record RemoveEntityReferenceGrainCommand
{
    [Id(0)]
    public required string SchemaName { get; init; }

    [Id(1)]
    public bool SkipReverseReference { get; init; }

    /// <summary>Set when a failed add is undone, so that its schema name stays free.</summary>
    [Id(2)]
    public bool KeepsNameFree { get; init; }
}