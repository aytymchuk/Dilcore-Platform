using Dilcore.Blueprints.Store.Entities.Fields;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Policies;

namespace Dilcore.Blueprints.Store.Entities;

public sealed class EntityDefinitionDocument : IDocumentEntity<Guid>, IHasConcurrencyToken, ISoftDeletable, IAuditableDocument
{
    public Guid Id { get; set; }
    public long ETag { get; set; }
    public bool IsDeleted { get; set; }
    /// <summary>Always stored as UTC (<see cref="DateTimeKind.Utc"/>).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Always stored as UTC (<see cref="DateTimeKind.Utc"/>).</summary>
    public DateTime UpdatedAt { get; set; }

    public required string SchemaName { get; set; }
    public required string DisplayName { get; set; }
    public string? Description { get; set; }
    public bool IsAbstract { get; set; }
    public Guid? ExtendsEntityId { get; set; }

    public List<FieldDefinitionDocument> Fields { get; set; } = [];
    public List<EntityReferenceDocument> References { get; set; } = [];
    public EntityMetadataDocument Metadata { get; set; } = new();
    public List<string> RetiredFieldPaths { get; set; } = [];
    public List<string> RetiredReferenceSchemaNames { get; set; } = [];
}