namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>A top-level field name that a base of the entity, or an entity based on it, already has.</summary>
[GenerateSerializer]
[Immutable]
public sealed record TakenFieldName
{
    [Id(0)]
    public required string SchemaName { get; init; }

    [Id(1)]
    public required string OwnerDisplayName { get; init; }

    [Id(2)]
    public bool IsOwnerDerived { get; init; }

    [Id(3)]
    public bool IsRetired { get; init; }
}