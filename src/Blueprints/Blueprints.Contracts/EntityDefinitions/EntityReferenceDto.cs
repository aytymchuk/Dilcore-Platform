namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class EntityReferenceDto
{
    public Guid Id { get; set; }
    public string SchemaName { get; set; } = string.Empty;
    public string ReferenceType { get; set; } = string.Empty;
    public Guid RelatedEntityDefinitionId { get; set; }
    public string RelatedEntitySchemaName { get; set; } = string.Empty;
    public string? ReverseSchemaName { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? RelatedEntityDisplayName { get; set; }
    public string? ReverseName { get; set; }
    public string? ReverseDescription { get; set; }
}