namespace Dilcore.Blueprints.Core.Features.EntityDefinitions;

public record FieldDefinitionParameters
{
    public string? SchemaName { get; init; }
    public required string DisplayName { get; init; }
    public required string Type { get; init; }
    public IReadOnlyList<FieldDefinitionParameters>? Fields { get; init; }
    public string? Description { get; init; }
}