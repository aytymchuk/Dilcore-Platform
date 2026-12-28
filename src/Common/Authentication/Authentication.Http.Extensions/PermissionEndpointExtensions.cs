using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;

namespace Dilcore.Authentication.Http.Extensions;

public static class PermissionEndpointExtensions
{
    /// <summary>
    /// Answers 403 unless the caller has the permission in the current tenant.
    /// </summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireAuthorization(RequireClaim);

        void RequireClaim(AuthorizationPolicyBuilder policy) =>
            policy.RequireClaim(UserConstants.PermissionsClaimType, permission);
    }
}