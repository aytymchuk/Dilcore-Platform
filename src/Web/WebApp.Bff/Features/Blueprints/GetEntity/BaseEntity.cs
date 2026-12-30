using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>An entity that this one gets fields and relationships from.</summary>
internal sealed record BaseEntity(
    Guid Id,
    string Name,
    IReadOnlyList<EntityField> Fields,
    IReadOnlyList<EntityRelationship> Relationships)
{
    public static BaseEntity From(BaseEntityDto basis) => new(
        basis.EntityId,
        basis.EntityDisplayName,
        basis.Fields.Select(EntityField.From).ToList(),
        basis.References.Select(EntityRelationship.From).ToList());
}