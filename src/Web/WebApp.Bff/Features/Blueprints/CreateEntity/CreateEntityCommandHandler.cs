using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

internal sealed class CreateEntityCommandHandler(IBlueprintsClient client, ApiAnswers answers)
    : ICommandHandler<CreateEntityCommand, CreatedEntityResponse>
{
    public async Task<Result<CreatedEntityResponse>> Handle(
        CreateEntityCommand command,
        CancellationToken cancellationToken)
    {
        var dto = ToDto(command.Request);

        var answer = await client.SafeCreateEntityDefinitionAsync(dto, cancellationToken);

        return answers.Read<EntityDefinitionDto, CreatedEntityResponse>(answer, CreatedEntityResponse.From);
    }

    private static CreateEntityDefinitionDto ToDto(CreateEntityRequest typed) => new()
    {
        SchemaName = typed.SchemaName,
        DisplayName = typed.Name ?? string.Empty,
        Description = typed.Description,
        IsAbstract = typed.BaseOnly,
        ExtendsEntityId = typed.BasedOn,
        References = ToReferences(typed.Relationships)
    };

    private static List<CreateEntityReferenceDto> ToReferences(List<AddRelationshipRequest?>? typed) =>
        typed?.OfType<AddRelationshipRequest>().Select(ToReference).ToList() ?? [];

    private static CreateEntityReferenceDto ToReference(AddRelationshipRequest typed) => typed.ToDto();
}