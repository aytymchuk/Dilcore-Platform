using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.DeleteEntity;

internal sealed class DeleteEntityCommandHandler(IBlueprintsClient client, ApiAnswers answers)
    : ICommandHandler<DeleteEntityCommand, DeletedEntityResponse>
{
    public async Task<Result<DeletedEntityResponse>> Handle(
        DeleteEntityCommand command,
        CancellationToken cancellationToken)
    {
        var answer = await client.SafeDeleteEntityDefinitionAsync(command.Id, cancellationToken);

        return answers.Read(answer, new DeletedEntityResponse(command.Id));
    }
}