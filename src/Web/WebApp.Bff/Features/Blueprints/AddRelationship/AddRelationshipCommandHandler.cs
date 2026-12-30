using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;

internal sealed class AddRelationshipCommandHandler(IBlueprintsClient client, ApiAnswers answers)
    : ICommandHandler<AddRelationshipCommand, EntityResponse>
{
    public async Task<Result<EntityResponse>> Handle(
        AddRelationshipCommand command,
        CancellationToken cancellationToken)
    {
        var dto = command.Request.ToDto();

        var answer = await client.SafeAddEntityReferenceAsync(command.Id, dto, cancellationToken);

        return answers.Read<EntityDefinitionDto, EntityResponse>(answer, EntityResponse.From);
    }
}