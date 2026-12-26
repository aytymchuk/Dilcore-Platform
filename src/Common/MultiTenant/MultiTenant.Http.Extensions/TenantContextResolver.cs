using Dilcore.MultiTenant.Abstractions.Exceptions;
using Microsoft.Extensions.Logging;

namespace Dilcore.MultiTenant.Http.Extensions;

/// <summary>
/// Resolves tenant context lazily using registered providers.
/// Scoped lifetime ensures resolution happens once per request.
/// </summary>
public sealed class TenantContextResolver : ITenantContextResolver
{
    private readonly IEnumerable<ITenantContextProvider> _providers;
    private readonly ILogger<TenantContextResolver> _logger;

    public TenantContextResolver(
        IEnumerable<ITenantContextProvider> providers,
        ILogger<TenantContextResolver> logger)
    {
        _providers = providers.OrderByDescending(GetProviderPriority);
        _logger = logger;
    }

    public ITenantContext Resolve()
    {
        if (TryResolve(out var tenantContext))
        {
            return tenantContext!;
        }

        _logger.LogNoTenantResolved();
        throw new TenantNotResolvedException("No tenant could be resolved from the current request.");
    }

    public bool TryResolve(out ITenantContext? tenantContext)
    {
        tenantContext = ResolveFromProviders();
        return tenantContext is not null;
    }

    private ITenantContext? ResolveFromProviders()
    {
        return _providers
            .Select(TryResolveProvider)
            .FirstOrDefault(context => context is not null);
    }

    private static int GetProviderPriority(ITenantContextProvider provider) => provider.Priority;

    private ITenantContext? TryResolveProvider(ITenantContextProvider provider)
    {
        var context = provider.GetTenantContext();
        if (context is null)
        {
            return null;
        }

        _logger.LogTenantResolved(provider.GetType().Name, context.Name ?? "Unknown");
        return context;
    }
}
