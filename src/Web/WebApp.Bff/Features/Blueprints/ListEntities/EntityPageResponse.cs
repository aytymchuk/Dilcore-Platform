using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

internal sealed record EntityPageResponse(IReadOnlyList<EntitySummary> Items, long TotalCount, int PageSize)
{
    public static EntityPageResponse From(PagedResult<EntityDefinitionDto> page) =>
        new(page.Items.Select(EntitySummary.From).ToList(), page.TotalCount, EntityPaging.PageSize);
}