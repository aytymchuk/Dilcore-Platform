namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>The bases of an entity and the entities based on it, with the relationship and field names they use.</summary>
[GenerateSerializer]
[Immutable]
public sealed record ReferenceChain
{
    [Id(0)]
    public Guid[] BaseIds { get; init; } = [];

    [Id(1)]
    public Guid[] DerivedIds { get; init; } = [];

    [Id(2)]
    public TakenReferenceName[] Taken { get; init; } = [];

    [Id(3)]
    public TakenFieldName[] Fields { get; init; } = [];
}