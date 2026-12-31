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
    private readonly ReferenceChainReader _chains;

    public CreateEntityDefinitionHandler(
        EntityDefinitionGrainAccessor grains,
        IMapper mapper,
        TakenFieldNamesReader takenNames,
        ReferenceChainReader chains)
    {
        _grains = grains;
        _mapper = mapper;
        _takenNames = takenNames;
        _chains = chains;
    }

    public async Task<Result<EntityDefinition>> Handle(
        CreateEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return Result.Fail<EntityDefinition>(new ValidationError("DisplayName is required."));
        }

        var command = await CreateGrainCommandAsync(request, cancellationToken);
        if (command.IsFailed)
        {
            return command.ToResult<EntityDefinition>();
        }

        return await CreateAsync(command.Value);
    }

    // With the names that its fields and relationships cannot take.
    private async Task<Result<CreateEntityDefinitionGrainCommand>> CreateGrainCommandAsync(
        CreateEntityDefinitionCommand request, CancellationToken cancellationToken)
    {
        var taken = await _takenNames.ReadForCreateAsync(request.ExtendsEntityId, cancellationToken);
        if (taken.IsFailed)
        {
            return taken.ToResult<CreateEntityDefinitionGrainCommand>();
        }

        var command = _mapper.Map<CreateEntityDefinitionGrainCommand>(request);
        var references = await _chains.ReadForCreateAsync(
            request.ExtendsEntityId, command.References, cancellationToken);
        if (references.IsFailed)
        {
            return references.ToResult<CreateEntityDefinitionGrainCommand>();
        }

        return Result.Ok(command with { TakenFieldNames = taken.Value, References = references.Value });
    }

    private async Task<Result<EntityDefinition>> CreateAsync(CreateEntityDefinitionGrainCommand command)
    {
        var relationships = _grains.GetRelationships();
        var result = await relationships.CreateEntityAsync(Guid.CreateVersion7(), command);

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