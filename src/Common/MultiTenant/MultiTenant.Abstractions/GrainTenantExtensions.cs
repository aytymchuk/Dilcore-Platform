namespace Dilcore.MultiTenant.Abstractions;

/// <summary>Checks the tenant in a grain key against the tenant of the call.</summary>
public static class GrainTenantExtensions
{
    public static bool IsCurrentTenant(this ITenantContextResolver resolver, Guid keyTenantId) =>
        resolver.TryResolve(out var context) && context?.Id == keyTenantId;

    public static void EnsureCurrentTenant(this ITenantContextResolver resolver, Guid keyTenantId)
    {
        if (resolver.IsCurrentTenant(keyTenantId))
        {
            return;
        }

        throw new InvalidOperationException("Tenant context is required and must match the tenant of the grain.");
    }
}