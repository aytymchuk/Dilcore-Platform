using Dilcore.WebApp.Constants;

namespace Dilcore.WebApp.Routing;

/// <summary>
/// Centralized helper for extracting tenant system names from URL paths.
/// Tenant routes follow the convention: /workspaces/{tenant}/...
/// </summary>
public static class TenantRouteHelper
{
    /// <summary>
    /// Extracts the tenant system name from a URL path.
    /// Returns null if the path is not a tenant-scoped route.
    /// </summary>
    public static string? ExtractTenantFromPath(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return ExtractTenantFromSegments(segments);
    }

    private static string? ExtractTenantFromSegments(string[] segments)
    {
        if (!HasTenantRoutePrefix(segments))
        {
            return null;
        }

        return segments[1];
    }

    private static bool HasTenantRoutePrefix(string[] segments)
    {
        if (segments.Length < 2)
        {
            return false;
        }

        return string.Equals(segments[0], WorkspaceRouteConstants.Prefix, StringComparison.OrdinalIgnoreCase);
    }
}
