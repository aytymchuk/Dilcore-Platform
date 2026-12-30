using System.Text.Json.Serialization;
using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>What the page of an entity shows and changes.</summary>
/// <param name="ETag">Sent as text, because a browser cannot hold every 64-bit number.</param>
/// <param name="FieldCount">The entity's own fields. Nested and inherited ones are not counted.</param>
/// <param name="Connects">The two names the entity connects when it is in between, else empty.</param>
/// <param name="Bases">Nearest first. Their fields and relationships are not among the entity's own.</param>
/// <param name="BasesIncomplete">A base is missing from <c>Bases</c>.</param>
/// <param name="DerivedIncomplete">The entities based on this one could not be read.</param>
/// <param name="RetiredFieldPaths">Schema name paths of removed fields, which a new field cannot take.</param>
internal sealed record EntityResponse(
    Guid Id,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long ETag,
    string SchemaName,
    string Name,
    string? Description,
    IReadOnlyList<string> Tags,
    bool BaseOnly,
    int FieldCount,
    BasedOnEntity? BasedOn,
    IReadOnlyList<EntityField> Fields,
    IReadOnlyList<string> RetiredFieldPaths,
    IReadOnlyList<EntityRelationship> Relationships,
    IReadOnlyList<string> Connects,
    IReadOnlyList<BaseEntity> Bases,
    bool BasesIncomplete,
    bool DerivedIncomplete,
    IReadOnlyList<DerivedEntity> Derived)
{
    public static EntityResponse From(EntityDefinitionDto entity) => new(
        entity.Id,
        entity.ETag,
        entity.SchemaName,
        entity.DisplayName,
        entity.Description,
        entity.Tags,
        entity.IsAbstract,
        entity.Fields.Count,
        BasedOnEntity.From(entity),
        entity.Fields.Select(EntityField.From).ToList(),
        entity.RetiredFieldPaths,
        entity.References.Select(EntityRelationship.From).ToList(),
        RelatedEntities.Connects(entity.References),
        entity.Bases.Select(BaseEntity.From).ToList(),
        entity.BasesIncomplete,
        entity.DerivedIncomplete,
        entity.Derived.Select(DerivedEntity.From).ToList());
}