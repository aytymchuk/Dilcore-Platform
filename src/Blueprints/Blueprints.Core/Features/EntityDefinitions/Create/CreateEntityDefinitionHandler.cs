using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;

public class CreateEntityDefinitionHandler
    : ICommandHandler<CreateEntityDefinitionCommand, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;
    private readonly TakenFieldNamesReader _takenNames;

    public CreateEntityDefinitionHandler(
        EntityDefinitionGrainAccessor grains, IMapper mapper, TakenFieldNamesReader takenNames)
    {
        _grains = grains;
        _mapper = mapper;
        _takenNames = takenNames;
    }

    public async Task<Result<EntityDefinition>> Handle(
        CreateEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return Result.Fail<EntityDefinition>(new ValidationError("DisplayName is required."));
        }

        var taken = await _takenNames.ReadForCreateAsync(request.ExtendsEntityId, cancellationToken);
        if (taken.IsFailed)
        {
            return taken.ToResult<EntityDefinition>();
        }

        return await CreateAsync(request, taken.Value);
    }

    private async Task<Result<EntityDefinition>> CreateAsync(
        CreateEntityDefinitionCommand request, TakenFieldName[] taken)
    {
        var grain = _grains.Get(Guid.CreateVersion7());

        var grainCommand = _mapper.Map<CreateEntityDefinitionGrainCommand>(request);
        var result = await grain.CreateAsync(grainCommand with { TakenFieldNames = taken });

        return MapCreateResult(result);
    }

    private Result<EntityDefinition> MapCreateResult(EntityDefinitionGrainResult result)
    {
        if (!result.IsSuccess)
        {
            return Result.Fail<EntityDefinition>(MapCreateError(result));
        }

        return Result.Ok(_mapper.Map<EntityDefinition>(result.Entity!));
    }

    private static FluentResults.IError MapCreateError(EntityDefinitionGrainResult result)
    {
        return result.ErrorCode switch
        {
            EntityDefinitionGrainResult.ValidationErrorCode =>
                new ValidationError(result.ErrorMessage ?? "Validation failed.") { Path = result.ErrorPath },
            EntityDefinitionGrainResult.AlreadyExistsCode =>
                new ConflictError(result.ErrorMessage ?? "Entity definition already exists."),
            _ => result.ToRelationshipError()
                ?? new ConflictError(result.ErrorMessage ?? "Failed to create entity definition.")
        };
    }
}