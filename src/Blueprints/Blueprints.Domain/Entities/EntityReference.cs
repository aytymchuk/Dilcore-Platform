namespace Dilcore.Blueprints.Domain.Entities;

public record EntityReference : IRelationshipSide
{
    public required string SchemaName { get; init; }
    public required EntityReferenceType ReferenceType { get; init; }
    public required Guid RelatedEntityDefinitionId { get; init; }
    public required string RelatedEntitySchemaName { get; init; }
    public string? ReverseSchemaName { get; init; }

    /// <summary>Null on relationships saved before ownership was stored. Read it through <see cref="EntityDefinition.IsLinkOwner"/>.</summary>
    public bool? OwnsLink { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }

    /// <summary>Null on relationships saved before sides had ids. Read it through <see cref="EntityDefinition.IdOf"/>.</summary>
    public Guid? RelationshipId { get; init; }

    /// <summary>Read from the related entity when a definition is returned. Never stored.</summary>
    public RelatedSide? Related { get; init; }
}