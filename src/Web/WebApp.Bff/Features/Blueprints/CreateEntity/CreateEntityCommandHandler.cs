using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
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
        ExtendsEntityId = typed.BasedOn
    };
}