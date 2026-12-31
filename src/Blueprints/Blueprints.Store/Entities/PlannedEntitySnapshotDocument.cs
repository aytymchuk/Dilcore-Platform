using Dilcore.Blueprints.Store.Entities.Fields;

namespace Dilcore.Blueprints.Store.Entities;

public sealed class PlannedEntitySnapshotDocument
{
    public Guid Id { get; set; }
    public required string SchemaName { get; set; }
    public required string DisplayName { get; set; }
    public string? Description { get; set; }
    public bool IsAbstract { get; set; }
    public Guid? ExtendsEntityId { get; set; }
    public List<FieldDefinitionDocument> Fields { get; set; } = [];
    public List<EntityReferenceDocument> References { get; set; } = [];
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; }
}