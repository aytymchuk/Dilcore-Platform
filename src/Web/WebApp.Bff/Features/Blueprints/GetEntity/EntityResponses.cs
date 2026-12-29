using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>Adds the name of the entity it is based on, which the API answers only by id.</summary>
internal sealed class EntityResponses(IBlueprintsClient client, ApiAnswers answers)
{
    public async Task<Result<EntityResponse>> FromAsync(
        Result<EntityDefinitionDto> answer,
        CancellationToken cancellationToken)
    {
        var entity = answers.Read<EntityDefinitionDto, EntityDefinitionDto>(answer, Same);
        if (entity.IsFailed)
        {
            return entity.ToResult<EntityResponse>();
        }

        if (entity.Value.ExtendsEntityId is { } basisId)
        {
            return await WithBasisAsync(entity.Value, basisId, cancellationToken);
        }

        return Result.Ok(EntityResponse.From(entity.Value, basedOn: null));
    }

    private async Task<Result<EntityResponse>> WithBasisAsync(
        EntityDefinitionDto entity,
        Guid basisId,
        CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetEntityDefinitionAsync(basisId, cancellationToken);

        return answers.Read<EntityDefinitionDto, EntityResponse>(answer, ToResponse);

        EntityResponse ToResponse(EntityDefinitionDto basis) =>
            EntityResponse.From(entity, new BasedOnEntity(basis.Id, basis.DisplayName));
    }

    private static EntityDefinitionDto Same(EntityDefinitionDto entity) => entity;
}