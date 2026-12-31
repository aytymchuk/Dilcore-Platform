namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class DerivedEntityDto
{
    public Guid EntityId { get; set; }
    public string EntityDisplayName { get; set; } = string.Empty;
    // The entity it is directly based on.
    public Guid? BasedOnEntityId { get; set; }
    public List<DerivedReferenceDto> References { get; set; } = [];
}