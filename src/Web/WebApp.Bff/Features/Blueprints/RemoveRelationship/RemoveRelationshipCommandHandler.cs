using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.RemoveRelationship;

internal sealed class RemoveRelationshipCommandHandler(IBlueprintsClient client, ApiAnswers answers)
    : ICommandHandler<RemoveRelationshipCommand, RemovedRelationshipResponse>
{
    public async Task<Result<RemovedRelationshipResponse>> Handle(
        RemoveRelationshipCommand command,
        CancellationToken cancellationToken)
    {
        var answer = await client.SafeRemoveEntityReferenceAsync(command.Id, command.SchemaName, cancellationToken);

        return answers.Read(answer, new RemovedRelationshipResponse(command.SchemaName));
    }
}