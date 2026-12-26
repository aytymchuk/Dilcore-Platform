using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;

public class UpdateEntityDefinitionHandler
    : ICommandHandler<UpdateEntityDefinitionCommand, EntityDefinition>
{
    private readonly IGrainFactory _grainFactory;
    private readonly IMapper _mapper;

    public UpdateEntityDefinitionHandler(IGrainFactory grainFactory, IMapper mapper)
    {
        _grainFactory = grainFactory;
        _mapper = mapper;
    }

    public async Task<Result<EntityDefinition>> Handle(
        UpdateEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        var grain = _grainFactory.GetGrain<IEntityDefinitionGrain>(request.Id);

        var grainCommand = _mapper.Map<UpdateEntityDefinitionGrainCommand>(request);
        var result = await grain.UpdateAsync(grainCommand);

        return MapUpdateResult(result);
    }

    private Result<EntityDefinition> MapUpdateResult(EntityDefinitionGrainResult result)
    {
        if (!result.IsSuccess)
        {
            return Result.Fail<EntityDefinition>(MapUpdateError(result));
        }

        return Result.Ok(_mapper.Map<EntityDefinition>(result.Entity!));
    }

    private static FluentResults.IError MapUpdateError(EntityDefinitionGrainResult result)
    {
        return result.ErrorCode switch
        {
            EntityDefinitionGrainResult.ETagMismatchCode =>
                new ConflictError(result.ErrorMessage ?? "ETag mismatch."),
            EntityDefinitionGrainResult.ValidationErrorCode =>
                new ValidationError(result.ErrorMessage ?? "Validation failed."),
            _ => new NotFoundError(result.ErrorMessage ?? "Entity definition not found.")
        };
    }
}
