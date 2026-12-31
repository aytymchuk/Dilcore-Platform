namespace Dilcore.Authentication.Abstractions;

/// <summary>
/// The only place where a role name decides what a user may do.
/// </summary>
public static class RolePermissions
{
    private static readonly Dictionary<string, string[]> Map = new(StringComparer.Ordinal)
    {
        [Roles.Owner] =
        [
            Permissions.WorkspaceAdminAccess,
            Permissions.WorkspaceSettingsUpdate,
            Permissions.WorkspaceBlueprintsManage,
            Permissions.WorkspaceDataRead,
            Permissions.WorkspaceDataWrite
        ],
        [Roles.Member] =
        [
            Permissions.WorkspaceDataRead,
            Permissions.WorkspaceDataWrite
        ]
    };

    /// <summary>
    /// Gets the permissions of the roles. A role that is not mapped grants none.
    /// </summary>
    public static IReadOnlyList<string> For(IEnumerable<string> roles)
    {
        return roles.SelectMany(PermissionsOf).Distinct().ToArray();
    }

    private static string[] PermissionsOf(string role) => Map.GetValueOrDefault(role, []);
}