namespace Dilcore.Authentication.Orleans.Extensions;

/// <summary>
/// Provides access to user context stored in Orleans RequestContext.
/// This allows user information to flow across grain calls.
/// </summary>
public static class OrleansUserContextAccessor
{
    private const string UserIdKey = "UserContext.Id";
    private const string UserEmailKey = "UserContext.Email";
    private const string UserFullNameKey = "UserContext.FullName";
    private const string UserTenantsKey = "UserContext.Tenants";
    private const string UserRolesKey = "UserContext.Roles";
    private const string UserPermissionsKey = "UserContext.Permissions";

    /// <summary>
    /// Sets the user context in Orleans RequestContext.
    /// </summary>
    /// <param name="userContext">The user context to store.</param>
    public static void SetUserContext(IUserContext? userContext)
    {
        if (userContext is null)
        {
            ClearUserContext();
            return;
        }

        SetUserContextValues(userContext);
    }

    private static void ClearUserContext()
    {
        RequestContext.Remove(UserIdKey);
        RequestContext.Remove(UserEmailKey);
        RequestContext.Remove(UserFullNameKey);
        RequestContext.Remove(UserTenantsKey);
        RequestContext.Remove(UserRolesKey);
        RequestContext.Remove(UserPermissionsKey);
    }

    private static void SetUserContextValues(IUserContext userContext)
    {
        SetOrRemove(UserIdKey, userContext.Id);
        SetOrRemove(UserEmailKey, userContext.Email);
        SetOrRemove(UserFullNameKey, userContext.FullName);
        SetOrRemoveValues(UserTenantsKey, userContext.Tenants);
        SetOrRemoveValues(UserRolesKey, userContext.Roles);
        SetOrRemoveValues(UserPermissionsKey, userContext.Permissions);
    }

    private static void SetOrRemove(string key, string? value)
    {
        if (value is not null)
        {
            RequestContext.Set(key, value);
            return;
        }

        RequestContext.Remove(key);
    }

    private static void SetOrRemoveValues(string key, IEnumerable<string> values)
    {
        if (values.Any())
        {
            RequestContext.Set(key, values.ToArray());
            return;
        }

        RequestContext.Remove(key);
    }

    /// <summary>
    /// Gets the user context from Orleans RequestContext.
    /// </summary>
    /// <returns>The user context if available, otherwise null.</returns>
    public static IUserContext? GetUserContext()
    {
        var id = RequestContext.Get(UserIdKey) as string;
        var email = RequestContext.Get(UserEmailKey) as string;
        var fullName = RequestContext.Get(UserFullNameKey) as string;
        var tenants = RequestContext.Get(UserTenantsKey) as string[] ?? [];
        var roles = RequestContext.Get(UserRolesKey) as string[] ?? [];
        var permissions = RequestContext.Get(UserPermissionsKey) as string[] ?? [];

        if (IsEmptyUserContext(id, email, fullName, [.. tenants, .. roles, .. permissions]))
        {
            return null;
        }

        return new UserContext(id ?? string.Empty, email, fullName, tenants, roles, permissions);
    }

    private static bool IsEmptyUserContext(
        string? id,
        string? email,
        string? fullName,
        string[] access)
    {
        var missingIdentity = id is null && email is null && fullName is null;
        var missingMembership = access.Length == 0;
        return missingIdentity && missingMembership;
    }
}