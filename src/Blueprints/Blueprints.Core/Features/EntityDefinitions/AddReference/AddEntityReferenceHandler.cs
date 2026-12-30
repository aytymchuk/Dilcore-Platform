using AutoMapper;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;

public class AddEntityReferenceHandler
    : ICommandHandler<AddEntityReferenceCommand, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;
    private readonly ReferenceChainReader _chains;

    public AddEntityReferenceHandler(
        EntityDefinitionGrainAccessor grains, IMapper mapper, ReferenceChainReader chains)
    {
        _grains = grains;
        _mapper = mapper;
        _chains = chains;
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

        var chains = await _chains.ReadPairAsync(
            request.EntityDefinitionId, request.RelatedEntityDefinitionId, cancellationToken);
        if (chains.IsFailed)
        {
            return chains.ToResult<EntityDefinition>();
        }

        return await AddAsync(request.EntityDefinitionId, CreateGrainCommand(request, targetDto), chains.Value);
    }

    private async Task<Result<EntityDefinition>> AddAsync(
        Guid entityId, AddEntityReferenceGrainCommand command, ReferenceChains chains)
    {
        var chained = command with { Chain = chains.Own, RelatedChain = chains.Related };
        var result = await _grains.GetRelationships().AddAsync(entityId, chained);
        return MapAddReferenceResult(result);
    }

    private Task<EntityDefinitionGrainDto?> LoadTargetAsync(Guid relatedEntityDefinitionId)
    {
        return _grains.Get(relatedEntityDefinitionId).GetAsync();
    }

    private static AddEntityReferenceGrainCommand CreateGrainCommand(
        AddEntityReferenceCommand request,
        EntityDefinitionGrainDto target)
    {
        return new AddEntityReferenceGrainCommand
        {
            SchemaName = request.SchemaName,
            ReferenceType = request.ReferenceType.ToString(),
            RelatedEntityDefinitionId = request.RelatedEntityDefinitionId,
            RelatedEntitySchemaName = target.SchemaName,
            RelatedEntityDisplayName = target.DisplayName,
            Name = request.Name,
            Description = request.Description,
            RequestedReverseSchemaName = request.ReverseSchemaName,
            ReverseName = request.ReverseName,
            ReverseDescription = request.ReverseDescription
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