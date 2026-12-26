using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;

public class AddEntityReferenceHandler
    : ICommandHandler<AddEntityReferenceCommand, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;

    public AddEntityReferenceHandler(EntityDefinitionGrainAccessor grains, IMapper mapper)
    {
        _grains = grains;
        _mapper = mapper;
    }

    public async Task<Result<EntityDefinition>> Handle(
        AddEntityReferenceCommand request, CancellationToken cancellationToken)
    {
        var targetDto = await LoadTargetAsync(request.RelatedEntityDefinitionId);
        if (targetDto is null)
        {
            return Result.Fail<EntityDefinition>(
                new NotFoundError("Referenced entity definition not found."));
        }

        var grainCommand = CreateGrainCommand(request, targetDto.SchemaName);
        var sourceGrain = _grains.Get(request.EntityDefinitionId);
        var result = await sourceGrain.AddReferenceAsync(grainCommand);
        return MapAddReferenceResult(result);
    }

    private Task<EntityDefinitionGrainDto?> LoadTargetAsync(Guid relatedEntityDefinitionId)
    {
        return _grains.Get(relatedEntityDefinitionId).GetAsync();
    }

    private static AddEntityReferenceGrainCommand CreateGrainCommand(
        AddEntityReferenceCommand request,
        string relatedEntitySchemaName)
    {
        return new AddEntityReferenceGrainCommand
        {
            SchemaName = request.SchemaName,
            ReferenceType = request.ReferenceType.ToString(),
            RelatedEntityDefinitionId = request.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = relatedEntitySchemaName
        };
    }

    private Result<EntityDefinition> MapAddReferenceResult(EntityDefinitionGrainResult result)
    {
        if (!result.IsSuccess)
        {
            var error = result.ToFluentError(
                "Entity definition not found.",
                "Validation failed.",
                "Failed to add reference.");
            return Result.Fail<EntityDefinition>(error);
        }

        if (result.Entity is null)
        {
            return Result.Fail<EntityDefinition>(
                new UnexpectedError("Grain returned success without entity for added reference."));
        }

        return Result.Ok(_mapper.Map<EntityDefinition>(result.Entity));
    }
}