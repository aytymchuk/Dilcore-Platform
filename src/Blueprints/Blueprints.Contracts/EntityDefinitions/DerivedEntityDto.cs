namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class DerivedEntityDto
{
    public Guid EntityId { get; set; }
    public string EntityDisplayName { get; set; } = string.Empty;
    public List<DerivedReferenceDto> References { get; set; } = [];
}