using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

internal sealed class ListEntitiesQueryHandler(IBlueprintsClient client, ApiAnswers answers)
    : IQueryHandler<ListEntitiesQuery, EntityPageResponse>
{
    public async Task<Result<EntityPageResponse>> Handle(ListEntitiesQuery request, CancellationToken cancellationToken)
    {
        var skip = EntityPaging.Skip(request.Page);
        var page = await ReadAsync(skip, EntityPaging.PageSize, request.Filter, cancellationToken);
        if (page.IsFailed)
        {
            return page;
        }

        var mayHaveMore = page.Value.HasEntities is false && request.Filter != EntityFilter.None;
        if (mayHaveMore)
        {
            return await AskForAnyAsync(page.Value, cancellationToken);
        }

        return page;
    }

    // The filter found nothing, so the page has to say whether there is anything to find.
    private async Task<Result<EntityPageResponse>> AskForAnyAsync(
        EntityPageResponse none, CancellationToken cancellationToken)
    {
        var any = await ReadAsync(0, 1, EntityFilter.None, cancellationToken);
        if (any.IsFailed)
        {
            return any;
        }

        return Result.Ok(none with { HasEntities = any.Value.HasEntities });
    }

    private async Task<Result<EntityPageResponse>> ReadAsync(
        int skip, int take, EntityFilter filter, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetEntityDefinitionsAsync(
            skip, take, filter.Search, filter.IsAbstract, filter.Tags, cancellationToken);

        return answers.Read<PagedResult<EntityDefinitionDto>, EntityPageResponse>(answer, EntityPageResponse.From);
    }
}