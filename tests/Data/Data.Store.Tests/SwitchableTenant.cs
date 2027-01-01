using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Data.Store.Tests;

/// <summary>The tenant a test is working for. A test changes it between calls.</summary>
internal sealed class SwitchableTenant : ITenantContextResolver
{
    public ITenantContext? Current { get; private set; }

    public void SwitchTo(string storagePrefix) =>
        Current = new TenantContext(Guid.CreateVersion7(), storagePrefix, storagePrefix);

    public ITenantContext Resolve() => Current!;

    public bool TryResolve(out ITenantContext? tenantContext)
    {
        tenantContext = Current;
        return Current is { };
    }
}