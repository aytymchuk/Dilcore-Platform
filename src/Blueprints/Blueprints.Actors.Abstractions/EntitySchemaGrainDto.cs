namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>The shape of an entity. The fields and relationships are its own and those of its bases, and its own win.</summary>
[GenerateSerializer]
[Immutable]
[Alias("Dilcore.Blueprints.Actors.Abstractions.EntitySchemaGrainDto")]
public sealed record EntitySchemaGrainDto
{
    [Id(0)]
    public Guid Id { get; init; }

    [Id(1)]
    public required string SchemaName { get; init; }

    [Id(2)]
    public required string DisplayName { get; init; }

    [Id(3)]
    public bool IsAbstract { get; init; }

    [Id(4)]
    public FieldDefinitionGrainDto[] Fields { get; init; } = [];

    [Id(5)]
    public EntityReferenceGrainDto[] References { get; init; } = [];
}