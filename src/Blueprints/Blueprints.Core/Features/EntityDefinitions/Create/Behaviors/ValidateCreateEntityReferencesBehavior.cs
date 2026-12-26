using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using MediatR;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

public sealed class ValidateCreateEntityReferencesBehavior
    : IPipelineBehavior<CreateEntityDefinitionCommand, Result<EntityDefinition>>
{
    private readonly EntityDefinitionGrainAccessor _grains;

    public ValidateCreateEntityReferencesBehavior(EntityDefinitionGrainAccessor grains)
    {
        _grains = grains;
    }

    public async Task<Result<EntityDefinition>> Handle(
        CreateEntityDefinitionCommand request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        if (request.References is not { Count: > 0 })
        {
            return await next(cancellationToken);
        }

        var missingReference = await FindMissingReferenceAsync(request.References);
        if (missingReference is not null)
        {
            return missingReference;
        }

        return await next(cancellationToken);
    }

    private async Task<Result<EntityDefinition>?> FindMissingReferenceAsync(
        IReadOnlyList<EntityReferenceParameters> references)
    {
        var tasks = references.Select(GetReferencedEntityAsync).ToList();
        var results = await Task.WhenAll(tasks);

        return results
            .Zip(references, CreateMissingFromPair)
            .FirstOrDefault(missing => missing is not null);
    }

    private Task<EntityDefinitionGrainDto?> GetReferencedEntityAsync(EntityReferenceParameters reference) =>
        _grains.Get(reference.RelatedEntityDefinitionId).GetAsync();

    private static Result<EntityDefinition>? CreateMissingFromPair(
        EntityDefinitionGrainDto? entity,
        EntityReferenceParameters reference) =>
        CreateMissingReferenceError(entity, reference.RelatedEntityDefinitionId);

    private static Result<EntityDefinition>? CreateMissingReferenceError(
        EntityDefinitionGrainDto? entity,
        Guid relatedEntityDefinitionId)
    {
        if (entity is not null)
        {
            return null;
        }

        return Result.Fail<EntityDefinition>(
            new ValidationError($"Referenced entity definition '{relatedEntityDefinitionId}' does not exist."));
    }
}