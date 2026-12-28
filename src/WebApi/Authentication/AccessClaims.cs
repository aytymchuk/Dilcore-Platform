using System.Security.Claims;
using Dilcore.Authentication.Abstractions;

namespace Dilcore.WebApi.Authentication;

/// <summary>
/// Claims that grant access. They come from the stored membership only, never from a token.
/// </summary>
internal static class AccessClaims
{
    // Names under which sign-in providers put roles.
    private static readonly string[] Types =
    [
        ClaimTypes.Role,
        "role",
        "roles",
        UserConstants.TenantsClaimType,
        UserConstants.PermissionsClaimType
    ];

    public static ClaimsPrincipal Remove(ClaimsPrincipal principal)
    {
        return new ClaimsPrincipal(principal.Identities.Select(WithoutAccessClaims));
    }

    private static ClaimsIdentity WithoutAccessClaims(ClaimsIdentity identity)
    {
        var copy = identity.Clone();
        string[] types = [.. Types, copy.RoleClaimType];
        var claimed = copy.Claims.Where(claim => types.Contains(claim.Type, StringComparer.OrdinalIgnoreCase)).ToList();
        claimed.ForEach(copy.RemoveClaim);

        return copy;
    }

}