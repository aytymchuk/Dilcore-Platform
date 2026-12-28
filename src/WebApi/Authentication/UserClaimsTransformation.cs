using System.Security.Claims;
using Dilcore.Authentication.Abstractions;
using Dilcore.Identity.Actors.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Dilcore.WebApi.Extensions;

namespace Dilcore.WebApi.Authentication;

/// <summary>
/// Transforms claims by enriching them with tenant and role information from the user grain.
/// Replaces the default Auth0 implementation to support multi-tenancy.
/// </summary>
public class UserClaimsTransformation(
    IClusterClient clusterClient,
    ITenantContextResolver tenantContextResolver,
    ILogger<UserClaimsTransformation> logger)
    : IClaimsTransformation
{
    private const string TransformationMarkerClaim = "urn:dilcore:claims-transformed";

    // A token's claims carry its issuer, so a token cannot forge the marker.
    private const string TransformationIssuer = "urn:dilcore";

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (IsSettled(principal))
        {
            return principal;
        }

        var stripped = AccessClaims.Remove(principal);
        var userId = ResolveUserId(stripped);
        if (string.IsNullOrEmpty(userId))
        {
            return stripped;
        }

        return await TryEnrichAsync(stripped, userId);
    }

    // Anonymous principals grant nothing, and ours already hold the stored access.
    private static bool IsSettled(ClaimsPrincipal principal)
    {
        var isAnonymous = principal.Identity?.IsAuthenticated != true;
        var isTransformed = principal.HasClaim(IsTransformationMarker);

        return isAnonymous || isTransformed;
    }

    private static bool IsTransformationMarker(Claim claim) =>
        claim is { Type: TransformationMarkerClaim, Issuer: TransformationIssuer };

    private static string? ResolveUserId(ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst(UserConstants.SubjectClaimType)?.Value
            ?? principal.FindFirst(UserConstants.UserIdClaimType)?.Value;
    }

    // If loading fails, the caller keeps an identity without any access.
    private async Task<ClaimsPrincipal> TryEnrichAsync(ClaimsPrincipal stripped, string userId)
    {
        try
        {
            return await EnrichPrincipalAsync(stripped, userId);
        }
        catch (Exception ex)
        {
            logger.LogTransformationError(ex, userId);
            return stripped;
        }
    }

    private async Task<ClaimsPrincipal> EnrichPrincipalAsync(ClaimsPrincipal stripped, string userId)
    {
        var enriched = new ClaimsPrincipal(stripped.Identities.Select(CloneIdentity));
        if (enriched.Identity is not ClaimsIdentity identity)
        {
            return stripped;
        }

        identity.AddClaim(new Claim(TransformationMarkerClaim, "true", ClaimValueTypes.Boolean, TransformationIssuer));
        await AddGrainClaimsAsync(identity, userId);
        return enriched;
    }

    private static ClaimsIdentity CloneIdentity(ClaimsIdentity identity) => identity.Clone();

    private async Task AddGrainClaimsAsync(ClaimsIdentity clonedIdentity, string userId)
    {
        var userGrain = clusterClient.GetGrain<IUserGrain>(userId);
        var userProfile = await userGrain.GetProfileAsync();
        var tenantAccessList = await userGrain.GetTenantsAsync();
        var tenantIds = tenantAccessList.Select(GetTenantId).ToHashSet();

        AddProfileClaims(clonedIdentity, userProfile);
        AddTenantClaims(clonedIdentity, tenantIds);
        AddTenantRoleClaims(clonedIdentity, userId, tenantAccessList);
        logger.LogTenantsAdded(userId, tenantIds.Count);
    }

    private static void AddProfileClaims(ClaimsIdentity identity, UserResponse? userProfile)
    {
        if (userProfile == null)
        {
            return;
        }

        AddEmailClaim(identity, userProfile);
        AddNameClaim(identity, userProfile);
    }

    private static void AddEmailClaim(ClaimsIdentity identity, UserResponse userProfile)
    {
        var hasEmail = !string.IsNullOrEmpty(userProfile.Email);
        var missingEmailClaim = !identity.HasClaim(claim => claim.Type == ClaimTypes.Email);
        if (hasEmail && missingEmailClaim)
        {
            identity.AddClaim(new Claim(ClaimTypes.Email, userProfile.Email));
        }
    }

    private static void AddNameClaim(ClaimsIdentity identity, UserResponse userProfile)
    {
        if (!HasNameParts(userProfile))
        {
            return;
        }

        TryAddNameClaim(identity, userProfile);
    }

    private static bool HasNameParts(UserResponse userProfile)
    {
        return !string.IsNullOrEmpty(userProfile.FirstName) || !string.IsNullOrEmpty(userProfile.LastName);
    }

    private static void TryAddNameClaim(ClaimsIdentity identity, UserResponse userProfile)
    {
        var name = $"{userProfile.FirstName} {userProfile.LastName}".Trim();
        var canAddName = !string.IsNullOrEmpty(name) && !identity.HasClaim(claim => claim.Type == ClaimTypes.Name);
        if (canAddName)
        {
            identity.AddClaim(new Claim(ClaimTypes.Name, name));
        }
    }

    private static void AddTenantClaims(ClaimsIdentity identity, IEnumerable<string> tenantIds)
    {
        foreach (var tenantId in tenantIds)
        {
            AddTenantClaim(identity, tenantId);
        }
    }

    private static void AddTenantClaim(ClaimsIdentity identity, string tenantId)
    {
        if (identity.HasClaim(claim => claim.Type == UserConstants.TenantsClaimType && claim.Value == tenantId))
        {
            return;
        }

        identity.AddClaim(new Claim(UserConstants.TenantsClaimType, tenantId));
    }

    private void AddTenantRoleClaims(
        ClaimsIdentity identity,
        string userId,
        IReadOnlyList<TenantAccess> tenantAccessList)
    {
        if (!TryGetActiveTenantName(out var tenantName))
        {
            return;
        }

        AddRolesForTenant(identity, userId, tenantAccessList, tenantName);
    }

    private bool TryGetActiveTenantName(out string tenantName)
    {
        tenantName = string.Empty;
        if (!tenantContextResolver.TryResolve(out var tenantContext))
        {
            return false;
        }

        return HasUsableTenantContext(tenantContext, out tenantName);
    }

    private static bool HasUsableTenantContext(ITenantContext? tenantContext, out string tenantName)
    {
        tenantName = string.Empty;
        if (tenantContext == null)
        {
            return false;
        }

        return TryReadTenantName(tenantContext, out tenantName);
    }

    private static bool TryReadTenantName(ITenantContext tenantContext, out string tenantName)
    {
        tenantName = string.Empty;
        if (tenantContext.Id == Guid.Empty)
        {
            return false;
        }

        if (string.IsNullOrEmpty(tenantContext.Name))
        {
            return false;
        }

        tenantName = tenantContext.Name;
        return true;
    }

    private void AddRolesForTenant(
        ClaimsIdentity identity,
        string userId,
        IReadOnlyList<TenantAccess> tenantAccessList,
        string tenantName)
    {
        var currentTenantAccess = tenantAccessList
            .FirstOrDefault(access => access.TenantId.Equals(tenantName, StringComparison.OrdinalIgnoreCase));
        if (currentTenantAccess == null)
        {
            return;
        }

        AddRoleClaims(identity, currentTenantAccess.Roles);
        AddPermissionClaims(identity, currentTenantAccess.Roles);
        logger.LogRolesAdded(userId, tenantName, currentTenantAccess.Roles.Count);
    }

    private static string GetTenantId(TenantAccess tenant) => tenant.TenantId;

    private static void AddRoleClaims(ClaimsIdentity identity, IEnumerable<string> roles)
    {
        foreach (var role in roles)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
        }
    }

    private static void AddPermissionClaims(ClaimsIdentity identity, IEnumerable<string> roles)
    {
        foreach (var permission in RolePermissions.For(roles))
        {
            identity.AddClaim(new Claim(UserConstants.PermissionsClaimType, permission));
        }
    }
}