using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

/// <summary>What the address narrows the list to. Nothing narrows it when every part is null.</summary>
/// <param name="Search">The term to find, or null.</param>
/// <param name="Tags">The tags to have any of, separated by commas, which no tag holds. Or null.</param>
/// <param name="IsAbstract">True for the entities that are a base only, else null.</param>
internal sealed record EntityFilter(string? Search, string? Tags, bool? IsAbstract)
{
    public static EntityFilter None { get; } = new(null, null, null);

    public static EntityFilter Read(IQueryCollection query)
    {
        var tags = string.Join(',', query[RouteConstants.TagQuery].Where(HasText));
        var isBaseOnly = bool.TryParse(query[RouteConstants.BaseOnlyQuery], out var baseOnly) && baseOnly;

        return new EntityFilter(
            NullWhenBlank(query[RouteConstants.SearchQuery]),
            NullWhenBlank(tags),
            isBaseOnly ? true : null);
    }

    private static string? NullWhenBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static bool HasText(string? text) => string.IsNullOrWhiteSpace(text) is false;
}