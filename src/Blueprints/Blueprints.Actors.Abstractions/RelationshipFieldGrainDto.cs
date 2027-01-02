namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>A relationship of an entity as a field of its records.</summary>
[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Blueprints.Actors.Abstractions.RelationshipFieldGrainDto")]
public sealed record RelationshipFieldGrainDto
{
    [Id(0)]
    public required string Name { get; init; }

    /// <summary>True when the field holds a list of records.</summary>
    [Id(1)]
    public bool IsMany { get; init; }

    /// <summary>True when records of this entity keep the link. Otherwise those of the related entity do.</summary>
    [Id(2)]
    public bool IsStored { get; init; }

    [Id(3)]
    public bool IsOneToOne { get; init; }

    [Id(4)]
    public required string RelatedEntitySchemaName { get; init; }

    /// <summary>The name of the other side. Always set when the link is not stored here.</summary>
    [Id(5)]
    public string? CounterpartName { get; init; }
}