using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions;

public class EntityDefinitionGrainAccessor
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContextResolver _tenantContextResolver;

    public EntityDefinitionGrainAccessor(
        IGrainFactory grainFactory,
        ITenantContextResolver tenantContextResolver)
    {
        _grainFactory = grainFactory;
        _tenantContextResolver = tenantContextResolver;
    }

    public IEntityDefinitionGrain Get(Guid entityDefinitionId)
    {
        var tenantId = ResolveTenantId();
        return _grainFactory.GetGrain<IEntityDefinitionGrain>(
            entityDefinitionId,
            TenantGrainKey.Format(tenantId));
    }

    /// <summary>The tenant's grain for changes that touch both sides of a relationship.</summary>
    public IEntityRelationshipGrain GetRelationships() =>
        _grainFactory.GetGrain<IEntityRelationshipGrain>(TenantGrainKey.Format(ResolveTenantId()));

    /// <summary>The tenant's lock for changes to its model.</summary>
    public IEntityModelLockGrain GetModelLock() =>
        _grainFactory.GetGrain<IEntityModelLockGrain>(TenantGrainKey.Format(ResolveTenantId()));

    private Guid ResolveTenantId()
    {
        var tenant = _tenantContextResolver.Resolve();
        if (tenant.Id == Guid.Empty)
        {
            throw new TenantNotResolvedException("Tenant id is required to resolve an entity definition grain.");
        }

        return tenant.Id;
    }
}