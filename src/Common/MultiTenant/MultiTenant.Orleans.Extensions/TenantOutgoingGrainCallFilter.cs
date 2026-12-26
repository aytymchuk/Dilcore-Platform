namespace Dilcore.MultiTenant.Orleans.Extensions;

/// <summary>
/// Outgoing grain call filter that propagates tenant context from the current execution context
/// to Orleans RequestContext, ensuring tenant information flows across grain calls.
/// </summary>
public sealed class TenantOutgoingGrainCallFilter : IOutgoingGrainCallFilter
{
    private readonly ITenantContextResolver _tenantContextResolver;
    private readonly ILogger<TenantOutgoingGrainCallFilter> _logger;

    public TenantOutgoingGrainCallFilter(
        ITenantContextResolver tenantContextResolver,
        ILogger<TenantOutgoingGrainCallFilter> logger)
    {
        _tenantContextResolver = tenantContextResolver;
        _logger = logger;
    }

    /// <summary>
    /// Intercepts outgoing grain calls to propagate tenant context.
    /// </summary>
    public async Task Invoke(IOutgoingGrainCallContext context)
    {
        PropagateTenantContext(context);

        // Continue with the grain call
        await context.Invoke();
    }

    private void PropagateTenantContext(IOutgoingGrainCallContext context)
    {
        // Try to resolve tenant context from the current execution context
        if (TryGetTenantContext(out var tenantContext))
        {
            SetAndLogPropagated(context, tenantContext!);
            return;
        }

        ClearAndLogNotPropagated(context);
    }

    private bool TryGetTenantContext(out ITenantContext? tenantContext)
    {
        return _tenantContextResolver.TryResolve(out tenantContext) && tenantContext is not null;
    }

    private void SetAndLogPropagated(IOutgoingGrainCallContext context, ITenantContext tenantContext)
    {
        // Set tenant context in Orleans RequestContext for propagation
        OrleansTenantContextAccessor.SetTenantContext(tenantContext);

        _logger.LogTenantContextPropagated(
            context.Grain?.GetType().Name ?? "Unknown",
            context.InterfaceMethod?.Name ?? "Unknown",
            tenantContext.Name,
            tenantContext.StorageIdentifier);
    }

    private void ClearAndLogNotPropagated(IOutgoingGrainCallContext context)
    {
        // Clear any stale tenant context to prevent leakage between calls
        OrleansTenantContextAccessor.SetTenantContext(null);

        _logger.LogTenantContextNotPropagated(
            context.Grain?.GetType().Name ?? "Unknown",
            context.InterfaceMethod?.Name ?? "Unknown");
    }
}
