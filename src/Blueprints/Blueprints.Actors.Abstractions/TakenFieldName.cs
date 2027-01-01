namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>
/// A top-level schema name that a field, or a relationship side, already has. It is read from a base of the
/// entity, from an entity based on it, or from the entity itself.
/// </summary>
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

    [Id(4)]
    public bool IsRelationship { get; init; }
}