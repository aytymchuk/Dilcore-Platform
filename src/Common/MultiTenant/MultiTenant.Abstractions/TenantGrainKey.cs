namespace Dilcore.MultiTenant.Abstractions;

/// <summary>
/// Encodes and parses the tenant component of a tenant-scoped Orleans compound grain key.
/// The primary key is the resource id; the extension is the immutable tenant id.
/// </summary>
public static class TenantGrainKey
{
    public static string Format(Guid tenantId)
    {
        EnsureTenantId(tenantId);
        return tenantId.ToString("D");
    }

    public static Guid ParseTenantId(string? keyExtension)
    {
        if (!TryParseTenantId(keyExtension, out var tenantId))
        {
            throw new InvalidOperationException("Grain key is missing a valid tenant id.");
        }

        return tenantId;
    }

    public static bool TryParseTenantId(string? keyExtension, out Guid tenantId)
    {
        tenantId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(keyExtension))
        {
            return false;
        }

        return Guid.TryParse(keyExtension, out tenantId) && tenantId != Guid.Empty;
    }

    private static void EnsureTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id is required for a tenant-scoped grain key.", nameof(tenantId));
        }
    }
}