namespace Dilcore.MultiTenant.Orleans.Extensions;

/// <summary>
/// Reads the resource id and tenant id from a tenant-scoped compound grain identity.
/// </summary>
public static class TenantGrainIdentity
{
    public static Guid GetEntityId(GrainId grainId)
    {
        return grainId.GetGuidKey(out _);
    }

    public static Guid GetTenantId(GrainId grainId)
    {
        grainId.GetGuidKey(out var keyExtension);
        return TenantGrainKey.ParseTenantId(keyExtension);
    }
}