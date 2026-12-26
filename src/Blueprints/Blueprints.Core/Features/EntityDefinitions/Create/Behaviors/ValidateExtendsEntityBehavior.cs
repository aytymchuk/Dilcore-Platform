using Dilcore.Results.Abstractions;
using MediatR;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;

public sealed class ValidateExtendsEntityBehavior
    : IPipelineBehavior<CreateEntityDefinitionCommand, Result<EntityDefinition>>
{
    private readonly EntityDefinitionGrainAccessor _grains;

    public ValidateExtendsEntityBehavior(EntityDefinitionGrainAccessor grains)
    {
        _grains = grains;
    }

    public async Task<Result<EntityDefinition>> Handle(
        CreateEntityDefinitionCommand request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        if (request.ExtendsEntityId is null)
            return await next(cancellationToken);

        var grain = _grains.Get(request.ExtendsEntityId.Value);
        var dto = await grain.GetAsync();

        if (dto is null)
            return Result.Fail<EntityDefinition>(
                new ValidationError($"Referenced entity definition '{request.ExtendsEntityId}' does not exist."));

        return await next(cancellationToken);
    }
}