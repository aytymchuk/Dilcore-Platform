namespace Dilcore.Identity.Contracts.Permissions;

/// <summary>
/// The current user's permissions in one tenant.
/// </summary>
public class UserPermissionsDto
{
    /// <summary>
    /// System name of the tenant the permissions belong to.
    /// </summary>
    public string Tenant { get; set; } = string.Empty;

    public List<string> Permissions { get; set; } = [];
}