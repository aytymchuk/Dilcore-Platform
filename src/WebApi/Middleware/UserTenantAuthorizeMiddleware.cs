using System.Security.Claims;
using Dilcore.Authentication.Abstractions;
using Dilcore.Authentication.Abstractions.Exceptions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Http.Extensions;
using Dilcore.WebApi.Extensions;

namespace Dilcore.WebApi.Middleware;

/// <summary>
/// Middleware that enforces tenant access authorization.
/// Verifies that the authenticated user belongs to the requested tenant.
/// </summary>
public sealed class UserTenantAuthorizeMiddleware : IMiddleware
{
    private readonly ILogger<UserTenantAuthorizeMiddleware> _logger;
    private readonly ITenantContextResolver _tenantContextResolver;

    public UserTenantAuthorizeMiddleware(
        ILogger<UserTenantAuthorizeMiddleware> logger,
        ITenantContextResolver tenantContextResolver)
    {
        _logger = logger;
        _tenantContextResolver = tenantContextResolver;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (ShouldSkipAuthorization(context))
        {
            await next(context);
            return;
        }

        var tenantName = RequestedTenant(context);
        if (IsAllowed(context.User, tenantName))
        {
            await next(context);
            return;
        }

        throw CreateForbiddenException(context, tenantName);
    }

    private static bool ShouldSkipAuthorization(HttpContext context)
    {
        var isAnonymous = context.User.Identity?.IsAuthenticated != true;

        return context.IsExcludedFromMultiTenant() || isAnonymous;
    }

    // A tenant that does not resolve is still a requested one, and must answer like a forbidden one.
    private string? RequestedTenant(HttpContext context)
    {
        if (_tenantContextResolver.TryResolve(out var tenantContext))
        {
            return tenantContext!.Name ?? string.Empty;
        }

        return context.Request.Headers[TenantConstants.HeaderName];
    }

    // Without a requested tenant there is nothing to protect; enforcement reports that it is missing.
    private static bool IsAllowed(ClaimsPrincipal user, string? tenantName)
    {
        if (tenantName is null)
        {
            return true;
        }

        var userTenants = user.FindAll(UserConstants.TenantsClaimType)
            .Select(GetClaimValue)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return userTenants.Contains(tenantName);
    }

    private ForbiddenException CreateForbiddenException(HttpContext context, string? tenantName)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "unknown";
        _logger.LogTenantAccessForbidden(userId, tenantName ?? "unknown");

        return new ForbiddenException("Access to tenant is forbidden.");
    }

    private static string GetClaimValue(Claim claim) => claim.Value;
}