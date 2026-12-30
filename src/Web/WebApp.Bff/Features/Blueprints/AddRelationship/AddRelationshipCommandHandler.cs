using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;

internal sealed class AddRelationshipCommandHandler(IBlueprintsClient client, EntityResponses responses)
    : ICommandHandler<AddRelationshipCommand, EntityResponse>
{
    public async Task<Result<EntityResponse>> Handle(
        AddRelationshipCommand command,
        CancellationToken cancellationToken)
    {
        var dto = ToDto(command.Request);

        var answer = await client.SafeAddEntityReferenceAsync(command.Id, dto, cancellationToken);

        return await responses.FromSavedAsync(answer, cancellationToken);
    }

    private static CreateEntityReferenceDto ToDto(AddRelationshipRequest typed) => new()
    {
        SchemaName = typed.SchemaName,
        ReferenceType = typed.Type ?? string.Empty,
        RelatedEntityDefinitionId = typed.EntityId,
        Name = typed.Name,
        Description = typed.Description,
        ReverseSchemaName = typed.ReverseSchemaName,
        ReverseName = typed.ReverseName,
        ReverseDescription = typed.ReverseDescription
    };
}