namespace Dilcore.Blueprints.Actors.Abstractions;

[GenerateSerializer]
[Immutable]
public sealed record EntityReferenceGrainDto : Dilcore.Blueprints.Domain.Entities.IRelationshipSide
{
    [Id(0)]
    public required string SchemaName { get; init; }

    [Id(1)]
    public required string ReferenceType { get; init; }

    [Id(2)]
    public Guid RelatedEntityDefinitionId { get; init; }

    [Id(3)]
    public required string RelatedEntitySchemaName { get; init; }

    [Id(4)]
    public string? ReverseSchemaName { get; init; }

    [Id(5)]
    public bool? OwnsLink { get; init; }

    [Id(6)]
    public string? Name { get; init; }

    [Id(7)]
    public string? Description { get; init; }

    [Id(8)]
    public Guid? RelationshipId { get; init; }
}