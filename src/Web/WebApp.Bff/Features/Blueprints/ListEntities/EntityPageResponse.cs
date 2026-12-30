using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

/// <param name="HasEntities">The workspace has an entity, whether or not the filter finds one.</param>
internal sealed record EntityPageResponse(
    IReadOnlyList<EntitySummary> Items, long TotalCount, int PageSize, bool HasEntities)
{
    public static EntityPageResponse From(PagedResult<EntityDefinitionDto> page) =>
        new(page.Items.Select(EntitySummary.From).ToList(), page.TotalCount, EntityPaging.PageSize, page.TotalCount > 0);
}