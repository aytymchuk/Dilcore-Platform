using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateRelationship;

internal sealed class UpdateRelationshipCommandHandler(IBlueprintsClient client, EntityResponses responses)
    : ICommandHandler<UpdateRelationshipCommand, EntityResponse>
{
    public async Task<Result<EntityResponse>> Handle(
        UpdateRelationshipCommand command,
        CancellationToken cancellationToken)
    {
        var dto = ToDto(command.Request);

        var answer = await client.SafeUpdateEntityReferenceAsync(
            command.Id, command.SchemaName, dto, cancellationToken);

        return await responses.FromSavedAsync(answer, cancellationToken);
    }

    private static UpdateEntityReferenceDto ToDto(UpdateRelationshipRequest typed) => new()
    {
        ETag = typed.ETag,
        Name = typed.Name ?? string.Empty,
        Description = typed.Description,
        ReverseName = typed.ReverseName ?? string.Empty,
        ReverseDescription = typed.ReverseDescription
    };
}