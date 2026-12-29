using AutoMapper;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using Dilcore.Tenancy.Actors.Abstractions;
using FluentResults;

namespace Dilcore.Tenancy.Core.Features.Update;

/// <summary>
/// Changes the current tenant through its TenantGrain.
/// </summary>
public class UpdateTenantHandler : ICommandHandler<UpdateTenantCommand, Tenant>
{
    private readonly ITenantContext _tenantContext;
    private readonly IGrainFactory _grainFactory;
    private readonly IMapper _mapper;

    public UpdateTenantHandler(ITenantContext tenantContext, IGrainFactory grainFactory, IMapper mapper)
    {
        _tenantContext = tenantContext;
        _grainFactory = grainFactory;
        _mapper = mapper;
    }

    public async Task<Result<Tenant>> Handle(UpdateTenantCommand request, CancellationToken cancellationToken)
    {
        if (_tenantContext.Name is { } tenantName)
        {
            return await UpdateAsync(tenantName, request);
        }

        return Result.Fail<Tenant>(new ValidationError("Tenant name is required"));
    }

    private async Task<Result<Tenant>> UpdateAsync(string tenantName, UpdateTenantCommand request)
    {
        var command = new UpdateTenantGrainCommand
        {
            DisplayName = request.Name,
            Description = request.Description,
            ETag = request.ETag
        };

        var result = await _grainFactory.GetGrain<ITenantGrain>(tenantName).UpdateAsync(command);

        return Map(tenantName, result);
    }

    private Result<Tenant> Map(string tenantName, TenantUpdateResult result) => result.Status switch
    {
        TenantUpdateStatus.Updated => Result.Ok(_mapper.Map<Tenant>(result.Tenant)),
        TenantUpdateStatus.Outdated => Result.Fail<Tenant>(
            new ConflictError("The workspace was changed by someone else.")),
        _ => Result.Fail<Tenant>(new NotFoundError($"Tenant '{tenantName}' was not found."))
    };
}