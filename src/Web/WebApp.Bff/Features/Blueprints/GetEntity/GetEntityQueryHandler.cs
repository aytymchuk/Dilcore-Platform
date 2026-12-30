using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

internal sealed class GetEntityQueryHandler(IBlueprintsClient client, ApiAnswers answers)
    : IQueryHandler<GetEntityQuery, EntityResponse>
{
    public async Task<Result<EntityResponse>> Handle(GetEntityQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetEntityDefinitionAsync(request.Id, cancellationToken);

        return answers.Read<EntityDefinitionDto, EntityResponse>(answer, EntityResponse.From);
    }
}