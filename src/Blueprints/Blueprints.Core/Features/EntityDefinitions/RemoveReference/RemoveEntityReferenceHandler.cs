using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;

public class RemoveEntityReferenceHandler : ICommandHandler<RemoveEntityReferenceCommand>
{
    private readonly EntityDefinitionGrainAccessor _grains;

    public RemoveEntityReferenceHandler(EntityDefinitionGrainAccessor grains)
    {
        _grains = grains;
    }

    public async Task<Result> Handle(
        RemoveEntityReferenceCommand request, CancellationToken cancellationToken)
    {
        var command = new RemoveEntityReferenceGrainCommand
        {
            SchemaName = ReferenceSchemaNames.Normalize(request.SchemaName)
        };

        var result = await _grains.GetRelationships().RemoveAsync(request.EntityDefinitionId, command);
        if (!result.IsSuccess)
        {
            var error = result.ToFluentError(
                "Entity definition not found.",
                "Validation failed.",
                "Failed to remove reference.");
            return Result.Fail(error);
        }

        return Result.Ok();
    }
}