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
    // Schema name paths, such as "address.zip", of removed fields. They cannot be used again.
    public List<string> RetiredFieldPaths { get; set; } = [];
    public List<EntityReferenceDto> References { get; set; } = [];
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}