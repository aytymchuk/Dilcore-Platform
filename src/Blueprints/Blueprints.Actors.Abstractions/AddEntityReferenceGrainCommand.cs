namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
public sealed record AddEntityReferenceGrainCommand
{
    [Id(0)]
    public string? SchemaName { get; init; }

    [Id(1)]
    public required string ReferenceType { get; init; }

    [Id(2)]
    public required Guid RelatedEntityDefinitionId { get; init; }

    [Id(3)]
    public required string RelatedEntitySchemaName { get; init; }

    [Id(4)]
    public bool SkipReverseReference { get; init; }

    [Id(5)]
    public string? ReverseSchemaName { get; init; }

    [Id(6)]
    public bool? OwnsLink { get; init; }

    [Id(7)]
    public string? Name { get; init; }

    [Id(8)]
    public string? Description { get; init; }

    [Id(9)]
    public string? RequestedReverseSchemaName { get; init; }

    [Id(10)]
    public string? ReverseName { get; init; }

    [Id(11)]
    public string? ReverseDescription { get; init; }

    [Id(12)]
    public string? RelatedEntityDisplayName { get; init; }

    /// <summary>The platform chose the schema name, so a retired one gets the next number instead of a rejection.</summary>
    [Id(13)]
    public bool IsSchemaNameSuggested { get; init; }

    /// <summary>The chain of the entity that gets this side. No new name of its sides may be one of these.</summary>
    [Id(14)]
    public ReferenceChain Chain { get; init; } = new();

    /// <summary>The chain of the related entity, for the other side.</summary>
    [Id(15)]
    public ReferenceChain RelatedChain { get; init; } = new();
}