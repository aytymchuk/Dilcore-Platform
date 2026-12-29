using System.Text.Json.Serialization;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions.Update;

public class UpdateEntityReferenceDto
{
    // A 64-bit value exceeds JavaScript's safe integer range, so it travels as a string.
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public long ETag { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ReverseName { get; set; } = string.Empty;
    public string? ReverseDescription { get; set; }
}