using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.WebApi.IntegrationTests;

internal sealed class FixedTenantContextResolver : ITenantContextResolver
{
    private readonly ITenantContext _tenant;

    public FixedTenantContextResolver(string storageIdentifier)
    {
        _tenant = new TenantContext(Guid.NewGuid(), storageIdentifier, storageIdentifier);
    }

    public ITenantContext Resolve()
    {
        return _tenant;
    }

    public bool TryResolve(out ITenantContext? tenantContext)
    {
        tenantContext = _tenant;
        return true;
    }
}
