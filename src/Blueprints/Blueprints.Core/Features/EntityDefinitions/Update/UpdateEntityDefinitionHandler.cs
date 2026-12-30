using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;

public class UpdateEntityDefinitionHandler
    : ICommandHandler<UpdateEntityDefinitionCommand, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;
    private readonly TakenFieldNamesReader _takenNames;

    public UpdateEntityDefinitionHandler(
        EntityDefinitionGrainAccessor grains, IMapper mapper, TakenFieldNamesReader takenNames)
    {
        _grains = grains;
        _mapper = mapper;
        _takenNames = takenNames;
    }

    public async Task<Result<EntityDefinition>> Handle(
        UpdateEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        var taken = await ReadTakenNamesAsync(request, cancellationToken);
        if (taken.IsFailed)
        {
            return taken.ToResult<EntityDefinition>();
        }

        var grain = _grains.Get(request.Id);
        var grainCommand = _mapper.Map<UpdateEntityDefinitionGrainCommand>(request);
        var result = await grain.UpdateAsync(grainCommand with { TakenFieldNames = taken.Value });

        return MapUpdateResult(result);
    }

    // Without fields in the request there is no name to check.
    private Task<Result<TakenFieldName[]>> ReadTakenNamesAsync(
        UpdateEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        if (request.Fields is { Count: > 0 })
        {
            return _takenNames.ReadForUpdateAsync(request.Id, cancellationToken);
        }

        return Task.FromResult(Result.Ok<TakenFieldName[]>([]));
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
                new ValidationError(result.ErrorMessage ?? "Validation failed.") { Path = result.ErrorPath },
            _ => new NotFoundError(result.ErrorMessage ?? "Entity definition not found.")
        };
    }
}