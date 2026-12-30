namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>A relationship side of a base of an entity, or of an entity based on it.</summary>
[GenerateSerializer]
[Immutable]
public sealed record TakenReferenceName
{
    [Id(0)]
    public required Guid EntityId { get; init; }

    [Id(1)]
    public required string OwnerDisplayName { get; init; }

    [Id(2)]
    public bool IsOwnerDerived { get; init; }

    [Id(3)]
    public string? Name { get; init; }

    [Id(4)]
    public required string SchemaName { get; init; }
}