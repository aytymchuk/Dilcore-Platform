namespace Dilcore.MultiTenant.Http.Extensions.Tests;

/// <summary>
/// Example custom provider for testing/demonstration
/// </summary>
public class StaticTenantProvider : ITenantContextProvider
{
    private readonly ITenantContext? _context;

    public int Priority { get; }

    public StaticTenantProvider(ITenantContext? context, int priority = 100)
    {
        _context = context;
        Priority = priority;
    }

    public ITenantContext? GetTenantContext() => _context;
}
