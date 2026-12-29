using System.Text.Json.Serialization;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions.Update;

public class UpdateEntityDefinitionDto
{
    // A 64-bit value exceeds JavaScript's safe integer range, so it travels as a string.
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public long ETag { get; set; }
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public bool IsAbstract { get; set; }
    /// <summary>The whole field tree. Leave it out to keep the fields; send an empty list to remove them all.</summary>
    public List<FieldDefinitionDto>? Fields { get; set; }
    public List<string> Tags { get; set; } = [];
}