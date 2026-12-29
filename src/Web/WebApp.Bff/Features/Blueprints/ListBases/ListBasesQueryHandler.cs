using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListBases;

internal sealed class ListBasesQueryHandler(IBlueprintsClient client, ApiAnswers answers)
    : IQueryHandler<ListBasesQuery, BaseChoicesResponse>
{
    // The most the API gives at once.
    private const int ApiPageSize = 100;

    public async Task<Result<BaseChoicesResponse>> Handle(ListBasesQuery request, CancellationToken cancellationToken)
    {
        var all = await ReadRestAsync([], cancellationToken);
        if (all.IsFailed)
        {
            return all.ToResult<BaseChoicesResponse>();
        }

        return Result.Ok(BaseChoicesResponse.From(all.Value));
    }

    private async Task<Result<List<EntityDefinitionDto>>> ReadRestAsync(
        List<EntityDefinitionDto> read,
        CancellationToken cancellationToken)
    {
        var page = await ReadPageAsync(read.Count, cancellationToken);
        if (page.IsFailed)
        {
            return page.ToResult<List<EntityDefinitionDto>>();
        }

        read.AddRange(page.Value.Items);
        var isComplete = page.Value.Items.Count < ApiPageSize || read.Count >= page.Value.TotalCount;
        if (isComplete)
        {
            return Result.Ok(read);
        }

        return await ReadRestAsync(read, cancellationToken);
    }

    private async Task<Result<PagedResult<EntityDefinitionDto>>> ReadPageAsync(
        int skip,
        CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetEntityDefinitionsAsync(skip, ApiPageSize, ct: cancellationToken);

        return answers.Read<PagedResult<EntityDefinitionDto>, PagedResult<EntityDefinitionDto>>(answer, Same);
    }

    private static PagedResult<EntityDefinitionDto> Same(PagedResult<EntityDefinitionDto> page) => page;
}