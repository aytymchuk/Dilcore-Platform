namespace Dilcore.Authentication.Abstractions;

/// <summary>
/// Constants for user roles.
/// </summary>
public static class Roles
{
    /// <summary>
    /// Owner role for a tenant.
    /// </summary>
    public const string Owner = "Owner";

    /// <summary>
    /// Member of a tenant, with access to the App area only.
    /// </summary>
    public const string Member = "Member";
}