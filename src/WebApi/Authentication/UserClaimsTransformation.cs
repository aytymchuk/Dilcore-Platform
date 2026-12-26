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

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (!ShouldTransform(principal, out var userId))
        {
            return principal;
        }

        try
        {
            return await EnrichPrincipalAsync(principal, userId);
        }
        catch (Exception ex)
        {
            logger.LogTransformationError(ex, userId);
            return principal;
        }
    }

    private static bool ShouldTransform(ClaimsPrincipal principal, out string userId)
    {
        userId = string.Empty;
        if (principal.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        userId = ResolveUserId(principal) ?? string.Empty;
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        return !principal.HasClaim(claim => claim.Type == TransformationMarkerClaim);
    }

    private static string? ResolveUserId(ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst(UserConstants.SubjectClaimType)?.Value
            ?? principal.FindFirst(UserConstants.UserIdClaimType)?.Value;
    }

    private async Task<ClaimsPrincipal> EnrichPrincipalAsync(ClaimsPrincipal principal, string userId)
    {
        var clonedPrincipal = principal.Clone();
        var clonedIdentity = clonedPrincipal.Identity as ClaimsIdentity;
        if (clonedIdentity == null)
        {
            return principal;
        }

        clonedIdentity.AddClaim(new Claim(TransformationMarkerClaim, "true"));
        await AddGrainClaimsAsync(clonedIdentity, userId);
        return clonedPrincipal;
    }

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
}
