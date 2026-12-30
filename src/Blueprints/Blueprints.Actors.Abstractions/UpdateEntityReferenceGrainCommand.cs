namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
public sealed record UpdateEntityReferenceGrainCommand
{
    [Id(0)]
    public long ETag { get; init; }

    [Id(1)]
    public required string SchemaName { get; init; }

    [Id(2)]
    public required string Name { get; init; }

    [Id(3)]
    public string? Description { get; init; }

    [Id(4)]
    public required string ReverseName { get; init; }

    [Id(5)]
    public string? ReverseDescription { get; init; }

    /// <summary>The chain of the entity. A changed name may not be one of these.</summary>
    [Id(6)]
    public ReferenceChain Chain { get; init; } = new();

    /// <summary>The chain of the related entity, for a changed name of the other side.</summary>
    [Id(7)]
    public ReferenceChain RelatedChain { get; init; } = new();
}