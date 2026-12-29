using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListBases;

/// <summary>Counts an entity's fields together with those of everything it is based on.</summary>
internal static class InheritedFields
{
    public static int Count(EntityDefinitionDto entity, IReadOnlyDictionary<Guid, EntityDefinitionDto> byId) =>
        Chain(entity, byId).SelectMany(FieldNames).Distinct(StringComparer.OrdinalIgnoreCase).Count();

    // An entity is met once, so that a broken chain cannot go on forever.
    private static IEnumerable<EntityDefinitionDto> Chain(
        EntityDefinitionDto entity,
        IReadOnlyDictionary<Guid, EntityDefinitionDto> byId)
    {
        var seen = new HashSet<Guid>();
        var current = entity;
        while (current is not null && seen.Add(current.Id))
        {
            yield return current;
            current = BasisOf(current, byId);
        }
    }

    private static EntityDefinitionDto? BasisOf(
        EntityDefinitionDto entity,
        IReadOnlyDictionary<Guid, EntityDefinitionDto> byId) =>
        byId.GetValueOrDefault(entity.ExtendsEntityId ?? Guid.Empty);

    private static IEnumerable<string> FieldNames(EntityDefinitionDto entity) => entity.Fields.Select(NameOf);

    private static string NameOf(FieldDefinitionDto field) => field.SchemaName;
}