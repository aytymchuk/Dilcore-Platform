using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;

public class UpdateEntityReferenceHandler
    : ICommandHandler<UpdateEntityReferenceCommand, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;

    public UpdateEntityReferenceHandler(EntityDefinitionGrainAccessor grains, IMapper mapper)
    {
        _grains = grains;
        _mapper = mapper;
    }

    public async Task<Result<EntityDefinition>> Handle(
        UpdateEntityReferenceCommand request, CancellationToken cancellationToken)
    {
        var result = await _grains.GetRelationships()
            .UpdateAsync(request.EntityDefinitionId, CreateGrainCommand(request));

        return MapResult(result);
    }

    private static UpdateEntityReferenceGrainCommand CreateGrainCommand(UpdateEntityReferenceCommand request) => new()
    {
        ETag = request.ETag,
        SchemaName = ReferenceSchemaNames.Normalize(request.SchemaName),
        Name = request.Name,
        Description = request.Description,
        ReverseName = request.ReverseName,
        ReverseDescription = request.ReverseDescription
    };

    private Result<EntityDefinition> MapResult(EntityDefinitionGrainResult result)
    {
        if (result.IsSuccess)
        {
            return Result.Ok(_mapper.Map<EntityDefinition>(result.Entity!));
        }

        return Result.Fail<EntityDefinition>(result.ToFluentError(
            "Entity definition not found.",
            "Validation failed.",
            "Failed to update the relationship."));
    }
}