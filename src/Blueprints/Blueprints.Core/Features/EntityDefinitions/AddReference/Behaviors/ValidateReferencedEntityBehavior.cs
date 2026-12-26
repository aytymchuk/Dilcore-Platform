using Dilcore.Results.Abstractions;
using MediatR;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference.Behaviors;

public sealed class ValidateReferencedEntityBehavior
    : IPipelineBehavior<AddEntityReferenceCommand, Result<EntityDefinition>>
{
    private readonly EntityDefinitionGrainAccessor _grains;

    public ValidateReferencedEntityBehavior(EntityDefinitionGrainAccessor grains)
    {
        _grains = grains;
    }

    public async Task<Result<EntityDefinition>> Handle(
        AddEntityReferenceCommand request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        var grain = _grains.Get(request.RelatedEntityDefinitionId);
        var dto = await grain.GetAsync();

        if (dto is null)
        {
            return Result.Fail<EntityDefinition>(
                new NotFoundError("Referenced entity definition not found."));
        }

        return await next(cancellationToken);
    }
}