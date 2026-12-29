using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

internal sealed class GetEntityQueryHandler(IBlueprintsClient client, EntityResponses responses)
    : IQueryHandler<GetEntityQuery, EntityResponse>
{
    public async Task<Result<EntityResponse>> Handle(GetEntityQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetEntityDefinitionAsync(request.Id, cancellationToken);

        return await responses.FromAsync(answer, cancellationToken);
    }
}