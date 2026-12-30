namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class BaseEntityDto
{
    public Guid EntityId { get; set; }
    public string EntityDisplayName { get; set; } = string.Empty;
    public List<FieldDefinitionDto> Fields { get; set; } = [];
    public List<EntityReferenceDto> References { get; set; } = [];
}