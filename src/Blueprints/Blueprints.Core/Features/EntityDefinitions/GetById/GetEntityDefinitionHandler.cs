using AutoMapper;
using Dilcore.Results.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;

public class GetEntityDefinitionHandler : IQueryHandler<GetEntityDefinitionQuery, EntityDefinition>
{
    private readonly EntityDefinitionGrainAccessor _grains;
    private readonly IMapper _mapper;

    public GetEntityDefinitionHandler(EntityDefinitionGrainAccessor grains, IMapper mapper)
    {
        _grains = grains;
        _mapper = mapper;
    }

    public async Task<Result<EntityDefinition>> Handle(
        GetEntityDefinitionQuery request, CancellationToken cancellationToken)
    {
        var grain = _grains.Get(request.Id);
        var dto = await grain.GetAsync();

        if (dto is null)
            return Result.Fail<EntityDefinition>(new NotFoundError($"Entity definition '{request.Id}' not found."));

        return Result.Ok(_mapper.Map<EntityDefinition>(dto));
    }
}