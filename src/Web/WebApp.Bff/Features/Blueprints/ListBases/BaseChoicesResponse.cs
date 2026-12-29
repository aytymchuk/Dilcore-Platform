using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListBases;

internal sealed record BaseChoicesResponse(IReadOnlyList<BaseChoice> Items)
{
    public static BaseChoicesResponse From(IReadOnlyList<EntityDefinitionDto> entities)
    {
        // An entity added between two pages of the API shifts another one onto both.
        var once = entities.DistinctBy(IdOf).ToList();
        var byId = once.ToDictionary(IdOf);

        return new(once.OrderBy(NameOf, StringComparer.OrdinalIgnoreCase).Select(ToChoice).ToList());

        BaseChoice ToChoice(EntityDefinitionDto entity) =>
            new(entity.Id, entity.DisplayName, InheritedFields.Count(entity, byId));
    }

    private static Guid IdOf(EntityDefinitionDto entity) => entity.Id;

    private static string NameOf(EntityDefinitionDto entity) => entity.DisplayName;
}