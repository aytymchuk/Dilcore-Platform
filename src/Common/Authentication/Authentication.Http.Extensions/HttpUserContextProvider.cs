using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Dilcore.Authentication.Http.Extensions;

/// <summary>
/// Resolves user context from HTTP context using ClaimsPrincipal.
/// </summary>
public sealed class HttpUserContextProvider(IHttpContextAccessor httpContextAccessor) : IUserContextProvider
{
    public int Priority => 100;

    public IUserContext? GetUserContext()
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userId = ResolveUserId(user);
        if (userId == null)
        {
            return null;
        }

        return CreateUserContext(user, userId);
    }

    private static string? ResolveUserId(ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? user.FindFirst(UserConstants.SubjectClaimType)?.Value
               ?? user.FindFirst(UserConstants.UserIdClaimType)?.Value;
    }

    private static UserContext CreateUserContext(ClaimsPrincipal user, string userId)
    {
        var email = user.FindFirst(ClaimTypes.Email)?.Value
                    ?? user.FindFirst(UserConstants.EmailClaimType)?.Value;
        var fullName = user.FindFirst(ClaimTypes.Name)?.Value
                       ?? user.FindFirst(UserConstants.NameClaimType)?.Value;
        var tenants = user.FindAll(UserConstants.TenantsClaimType).Select(GetClaimValue);
        var roles = user.FindAll(ClaimTypes.Role).Select(GetClaimValue).Distinct();
        var permissions = user.FindAll(UserConstants.PermissionsClaimType).Select(GetClaimValue);

        return new UserContext(userId, email, fullName, tenants, roles, permissions);
    }

    private static string GetClaimValue(Claim claim) => claim.Value;
}