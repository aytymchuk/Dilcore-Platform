namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class CreateEntityReferenceDto
{
    public string? SchemaName { get; set; }
    public required string ReferenceType { get; set; }
    public required Guid RelatedEntityDefinitionId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? ReverseSchemaName { get; set; }
    public string? ReverseName { get; set; }
    public string? ReverseDescription { get; set; }
}