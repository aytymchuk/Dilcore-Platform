using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors;

internal static class EntityReferenceMapper
{
    public static EntityReferenceGrainDto ToGrainDto(EntityReference reference) =>
        new()
        {
            SchemaName = reference.SchemaName,
            ReferenceType = reference.ReferenceType.ToString(),
            RelatedEntityDefinitionId = reference.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = reference.RelatedEntitySchemaName,
            ReverseSchemaName = reference.ReverseSchemaName,
            OwnsLink = reference.OwnsLink,
            Name = reference.Name,
            Description = reference.Description,
            RelationshipId = reference.RelationshipId
        };

    /// <summary>The sides of a definition with the id and the link owner filled in, as old sides lack them.</summary>
    public static IEnumerable<EntityReferenceGrainDto> ToResolvedGrainDtos(EntityDefinition definition)
    {
        return definition.References.Select(Resolve);

        EntityReferenceGrainDto Resolve(EntityReference side) =>
            ToGrainDto(side) with { OwnsLink = definition.IsLinkOwner(side), RelationshipId = definition.IdOf(side) };
    }
}