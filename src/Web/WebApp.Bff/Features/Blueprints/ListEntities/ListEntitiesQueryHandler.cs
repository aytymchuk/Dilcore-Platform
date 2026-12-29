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
        var answer = await client.SafeGetEntityDefinitionsAsync(
            EntityPaging.Skip(request.Page), EntityPaging.PageSize, ct: cancellationToken);

        return answers.Read<PagedResult<EntityDefinitionDto>, EntityPageResponse>(answer, EntityPageResponse.From);
    }
}