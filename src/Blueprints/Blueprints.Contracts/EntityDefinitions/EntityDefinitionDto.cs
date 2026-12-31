using System.Text.Json.Serialization;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class EntityDefinitionDto
{
    public Guid Id { get; set; }
    // A 64-bit value exceeds JavaScript's safe integer range, so it travels as a string.
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public long ETag { get; set; }
    public string SchemaName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsAbstract { get; set; }
    public Guid? ExtendsEntityId { get; set; }
    public List<FieldDefinitionDto> Fields { get; set; } = [];
    // Platform-managed fields present on every entity definition. Read only and not part of create or update requests.
    public List<FieldDefinitionDto> SystemFields { get; set; } = [];
    // Schema name paths, such as "address.zip", of removed fields. They cannot be used again.
    public List<string> RetiredFieldPaths { get; set; } = [];
    public List<EntityReferenceDto> References { get; set; } = [];
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    // The bases of the entity, nearest first. Read only, and not part of Fields and References.
    public List<BaseEntityDto> Bases { get; set; } = [];
    // A base does not exist, cannot be read, or the chain of bases loops.
    public bool BasesIncomplete { get; set; }
    // The entities based on this one, at every level.
    public List<DerivedEntityDto> Derived { get; set; } = [];

    /// <summary>The derived entities could not be read, so <see cref="Derived"/> does not list them.</summary>
    public bool DerivedIncomplete { get; set; }
}