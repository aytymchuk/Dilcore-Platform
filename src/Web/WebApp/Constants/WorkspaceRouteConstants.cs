namespace Dilcore.WebApp.Constants;

public static class WorkspaceRouteConstants
{
    public const string Prefix = "workspaces";
    public const string TenantRoot = "/workspaces/{tenant}";
    public const string RouteParameter = "tenant";

    public static string ForTenant(string systemName) => $"/workspaces/{systemName}";
}
