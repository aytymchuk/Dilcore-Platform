using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Data.Actors;

internal static class TenantGuard
{
    public static bool IsCurrentTenant(ITenantContextResolver resolver, Guid keyTenantId) =>
        resolver.TryResolve(out var context) && context?.Id == keyTenantId;

    public static void EnsureCurrentTenant(ITenantContextResolver resolver, Guid keyTenantId)
    {
        if (IsCurrentTenant(resolver, keyTenantId))
        {
            return;
        }

        throw new InvalidOperationException("Grain tenant does not match the current tenant.");
    }
}