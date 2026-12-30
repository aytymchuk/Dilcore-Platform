namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
public sealed record EntityReferenceGrainParameter
{
    [Id(0)]
    public string? SchemaName { get; init; }

    [Id(1)]
    public required string ReferenceType { get; init; }

    [Id(2)]
    public required Guid RelatedEntityDefinitionId { get; init; }

    [Id(3)]
    public string? Name { get; init; }

    [Id(4)]
    public string? Description { get; init; }

    [Id(5)]
    public string? RequestedReverseSchemaName { get; init; }

    [Id(6)]
    public string? ReverseName { get; init; }

    [Id(7)]
    public string? ReverseDescription { get; init; }

    /// <summary>The chain of the new entity.</summary>
    [Id(8)]
    public ReferenceChain Chain { get; init; } = new();

    /// <summary>The chain of the related entity.</summary>
    [Id(9)]
    public ReferenceChain RelatedChain { get; init; } = new();
}