using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

/// <summary>What one row of the list shows.</summary>
/// <param name="FieldCount">The entity's own fields. Nested and inherited ones are not counted.</param>
/// <param name="ConnectsTo">The name of each related entity, once.</param>
/// <param name="Connects">The two names an entity in between connects, else empty.</param>
internal sealed record EntitySummary(
    Guid Id,
    string SchemaName,
    string Name,
    string? Description,
    IReadOnlyList<string> Tags,
    int FieldCount,
    IReadOnlyList<string> ConnectsTo,
    IReadOnlyList<string> Connects,
    bool BaseOnly)
{
    public static EntitySummary From(EntityDefinitionDto entity) => new(
        entity.Id,
        entity.SchemaName,
        entity.DisplayName,
        entity.Description,
        entity.Tags,
        entity.Fields.Count,
        RelatedNames(entity.References),
        RelatedEntities.Connects(entity.References),
        entity.IsAbstract);

    private static List<string> RelatedNames(List<EntityReferenceDto> references) =>
        references.DistinctBy(RelatedId).Select(RelatedEntities.Name).ToList();

    private static Guid RelatedId(EntityReferenceDto reference) => reference.RelatedEntityDefinitionId;
}