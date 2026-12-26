using AutoMapper;
using Dilcore.Results.Abstractions;
using Dilcore.Tenancy.Actors.Abstractions;
using FluentResults;

namespace Dilcore.Tenancy.Core.Features.Create;

/// <summary>
/// Handles tenant creation by generating a kebab-case name and invoking TenantGrain.
/// </summary>
public class CreateTenantHandler : ICommandHandler<CreateTenantCommand, Tenant>
{
    private readonly IGrainFactory _grainFactory;
    private readonly IMapper _mapper;

    public CreateTenantHandler(IGrainFactory grainFactory, IMapper mapper)
    {
        _grainFactory = grainFactory ?? throw new ArgumentNullException(nameof(grainFactory));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<Result<Tenant>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        var systemNameResult = ResolveSystemName(request.Name);
        if (systemNameResult.IsFailed)
        {
            return Result.Fail<Tenant>(systemNameResult.Errors);
        }

        var grain = _grainFactory.GetGrain<ITenantGrain>(systemNameResult.Value);
        var existsError = await EnsureTenantDoesNotExistAsync(grain);
        if (existsError is not null)
        {
            return existsError;
        }

        return await CreateTenantAsync(grain, request);
    }

    private static Result<string> ResolveSystemName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Fail<string>(new ValidationError("Name is required"));
        }

        var systemName = Tenant.ToKebabCase(name);
        if (string.IsNullOrWhiteSpace(systemName))
        {
            return Result.Fail<string>(new ValidationError("Tenant name is invalid after normalization"));
        }

        return Result.Ok(systemName);
    }

    private static async Task<Result<Tenant>?> EnsureTenantDoesNotExistAsync(ITenantGrain grain)
    {
        var existingTenant = await grain.GetAsync();
        if (existingTenant is not { IsCreated: true })
        {
            return null;
        }

        return Result.Fail<Tenant>(new ConflictError("Tenant already exists"));
    }

    private async Task<Result<Tenant>> CreateTenantAsync(ITenantGrain grain, CreateTenantCommand request)
    {
        var command = new CreateTenantGrainCommand
        {
            DisplayName = request.Name,
            Description = request.Description
        };

        var result = await grain.CreateAsync(command);
        return MapCreateResult(result);
    }

    private Result<Tenant> MapCreateResult(TenantCreationResult result)
    {
        if (!result.IsSuccess)
        {
            return Result.Fail<Tenant>(new ConflictError(result?.ErrorMessage ?? "Failed to create tenant"));
        }

        if (result.Tenant is null || !result.Tenant.IsCreated)
        {
            return Result.Fail<Tenant>("Tenant creation failed");
        }

        return Result.Ok(_mapper.Map<Tenant>(result.Tenant));
    }
}
