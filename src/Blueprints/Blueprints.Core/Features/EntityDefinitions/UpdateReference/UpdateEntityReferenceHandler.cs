using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;

public class UpdateEntityReferenceHandler
    : ICommandHandler<UpdateEntityReferenceCommand, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;
    private readonly ReferenceChainReader _chains;

    public UpdateEntityReferenceHandler(
        EntityDefinitionGrainAccessor grains, IMapper mapper, ReferenceChainReader chains)
    {
        _grains = grains;
        _mapper = mapper;
        _chains = chains;
    }

    public async Task<Result<EntityDefinition>> Handle(
        UpdateEntityReferenceCommand request, CancellationToken cancellationToken)
    {
        var command = CreateGrainCommand(request);
        var chains = await _chains.ReadForSideAsync(
            request.EntityDefinitionId, command.SchemaName, cancellationToken);
        if (chains.IsFailed)
        {
            return chains.ToResult<EntityDefinition>();
        }

        var result = await _grains.GetRelationships().UpdateAsync(
            request.EntityDefinitionId,
            command with { Chain = chains.Value.Own, RelatedChain = chains.Value.Related });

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