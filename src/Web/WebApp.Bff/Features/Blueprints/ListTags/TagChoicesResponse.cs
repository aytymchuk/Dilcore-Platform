using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListTags;

/// <summary>The tags the list of entities can be narrowed to.</summary>
internal sealed record TagChoicesResponse(IReadOnlyList<string> Tags)
{
    public static TagChoicesResponse From(EntityTagsDto tags) => new(tags.Tags);
}