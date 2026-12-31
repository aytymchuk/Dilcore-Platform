using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;

namespace Dilcore.Data.Core.Features.Records.Commands.Create;

public class RecordGrainAccessor
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITenantContextResolver _tenantContextResolver;

    public RecordGrainAccessor(IGrainFactory grainFactory, ITenantContextResolver tenantContextResolver)
    {
        _grainFactory = grainFactory;
        _tenantContextResolver = tenantContextResolver;
    }

    public IEntitySchemaGrain GetEntitySchema() =>
        _grainFactory.GetGrain<IEntitySchemaGrain>(TenantGrainKey.Format(ResolveTenantId()));

    public IEntityDataGrain GetEntityData(string entitySchemaName, Guid recordId) =>
        _grainFactory.GetGrain<IEntityDataGrain>(RecordGrainKey.Format(ResolveTenantId(), entitySchemaName, recordId));

    private Guid ResolveTenantId()
    {
        var tenant = _tenantContextResolver.Resolve();
        if (tenant.Id == Guid.Empty)
        {
            throw new TenantNotResolvedException("Tenant id is required to resolve a record grain.");
        }

        return tenant.Id;
    }
}