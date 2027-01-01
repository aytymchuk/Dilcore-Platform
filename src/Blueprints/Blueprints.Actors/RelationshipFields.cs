using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

/// <summary>Describes a relationship side as a record field.</summary>
internal static class RelationshipFields
{
    public static RelationshipFieldGrainDto Describe(
        EntityDefinitionGrainDto entity, EntityReferenceGrainDto side, EntityDefinitionGrainDto? related)
    {
        var type = TypeOf(side);
        var counterpart = related?.References.FindCounterpart(side, entity.Id, entity.SchemaName);

        return new RelationshipFieldGrainDto
        {
            Name = side.SchemaName,
            IsMany = type == EntityReferenceType.OneToMany,
            IsStored = IsStored(entity, side),
            IsOneToOne = type == EntityReferenceType.OneToOne,
            RelatedEntitySchemaName = related?.SchemaName ?? side.RelatedEntitySchemaName,
            CounterpartName = counterpart?.SchemaName
        };
    }

    // A link kept by the related entity can be read only under the name of the side there.
    public static bool IsUsable(RelationshipFieldGrainDto field) => field.IsStored || field.CounterpartName is { };

    // Sides saved without an owner derive it from all the entity's sides.
    private static bool IsStored(EntityDefinitionGrainDto entity, EntityReferenceGrainDto side)
    {
        var sides = entity.References.Select(ToReference).ToArray();
        var definition = new EntityDefinition(references: sides)
        {
            Id = entity.Id,
            SchemaName = entity.SchemaName,
            DisplayName = entity.DisplayName
        };

        return definition.IsLinkOwner(sides[Array.IndexOf(entity.References, side)]);
    }

    private static EntityReference ToReference(EntityReferenceGrainDto side) =>
        new()
        {
            SchemaName = side.SchemaName,
            ReferenceType = TypeOf(side),
            RelatedEntityDefinitionId = side.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = side.RelatedEntitySchemaName,
            ReverseSchemaName = side.ReverseSchemaName,
            OwnsLink = side.OwnsLink
        };

    private static EntityReferenceType TypeOf(EntityReferenceGrainDto side) =>
        Enum.Parse<EntityReferenceType>(side.ReferenceType, ignoreCase: true);
}