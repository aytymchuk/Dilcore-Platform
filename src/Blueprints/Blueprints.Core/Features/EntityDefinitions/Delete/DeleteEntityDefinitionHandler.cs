using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;

public class DeleteEntityDefinitionHandler : ICommandHandler<DeleteEntityDefinitionCommand>
{
    private readonly EntityDefinitionGrainAccessor _grains;

    public DeleteEntityDefinitionHandler(EntityDefinitionGrainAccessor grains)
    {
        _grains = grains;
    }

    public async Task<Result> Handle(DeleteEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        var grain = _grains.Get(request.Id);
        var result = await grain.DeleteAsync();

        if (result.IsSuccess)
        {
            return Result.Ok();
        }

        return Result.Fail(result.ToFluentError(
            "Entity definition not found.",
            "Validation failed.",
            "Failed to delete entity definition."));
    }
}