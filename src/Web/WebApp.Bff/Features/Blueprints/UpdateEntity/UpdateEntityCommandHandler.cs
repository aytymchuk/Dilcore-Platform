using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateEntity;

internal sealed class UpdateEntityCommandHandler(IBlueprintsClient client, EntityResponses responses)
    : ICommandHandler<UpdateEntityCommand, EntityResponse>
{
    public async Task<Result<EntityResponse>> Handle(UpdateEntityCommand command, CancellationToken cancellationToken)
    {
        var dto = ToDto(command.Request);

        var answer = await client.SafeUpdateEntityDefinitionAsync(command.Id, dto, cancellationToken);

        return await responses.FromAsync(answer, cancellationToken);
    }

    // Leaving the fields out keeps them as they are.
    private static UpdateEntityDefinitionDto ToDto(UpdateEntityRequest typed) => new()
    {
        ETag = typed.ETag,
        DisplayName = typed.Name,
        Description = typed.Description,
        IsAbstract = typed.BaseOnly,
        Tags = typed.Tags ?? []
    };
}