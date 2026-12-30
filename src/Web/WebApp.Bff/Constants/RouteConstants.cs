namespace Dilcore.WebApp.Bff.Constants;

internal static class RouteConstants
{
    public const string Health = "/health";
    public const string CatchAll = "/{**path}";
    public const string Api = "/api/{**path}";
    public const string Bff = "/bff/{**path}";
    public const string Login = "/bff/login";
    public const string Logout = "/bff/logout";
    public const string BffGroup = "/bff";
    public const string Session = "/session";
    public const string Profile = "/profile";
    public const string Workspaces = "/workspaces";
    public const string WorkspaceParameter = "workspace";
    public const string Workspace = "/workspaces/{workspace}";
    public const string Permissions = "/workspaces/{workspace}/permissions";
    public const string Entities = "/workspaces/{workspace}/entities";
    public const string Entity = "/workspaces/{workspace}/entities/{id:guid}";
    public const string Relationships = "/workspaces/{workspace}/entities/{id:guid}/relationships";
    public const string Relationship = "/workspaces/{workspace}/entities/{id:guid}/relationships/{schemaName}";
    public const string EntityBases = "/workspaces/{workspace}/entity-bases";
    public const string EntityTags = "/workspaces/{workspace}/entity-tags";
    public const string PageQuery = "page";
    public const string SearchQuery = "search";
    public const string TagQuery = "tag";
    public const string BaseOnlyQuery = "baseOnly";
    public const string Home = "/";
    public const string LoginFailed = "/login-failed";
    public const string Assets = "/assets";
    public const string IndexFile = "index.html";
}