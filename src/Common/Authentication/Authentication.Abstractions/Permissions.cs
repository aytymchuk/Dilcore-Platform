namespace Dilcore.Authentication.Abstractions;

/// <summary>
/// Named rights that a role grants in the current tenant.
/// </summary>
public static class Permissions
{
    public const string WorkspaceAdminAccess = "workspace.admin.access";

    public const string WorkspaceSettingsUpdate = "workspace.settings.update";

    public const string WorkspaceBlueprintsManage = "workspace.blueprints.manage";

    public const string WorkspaceDataRead = "workspace.data.read";

    public const string WorkspaceDataWrite = "workspace.data.write";
}