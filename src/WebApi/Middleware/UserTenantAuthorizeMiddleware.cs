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
        if (ShouldSkipAuthorization(context, out var tenantContext))
        {
            await next(context);
            return;
        }

        if (HasTenantAccess(context.User, tenantContext))
        {
            await next(context);
            return;
        }

        throw CreateForbiddenException(context, tenantContext);
    }

    private bool ShouldSkipAuthorization(HttpContext context, out ITenantContext? tenantContext)
    {
        tenantContext = null;
        if (context.IsExcludedFromMultiTenant())
        {
            return true;
        }

        if (!_tenantContextResolver.TryResolve(out tenantContext))
        {
            return true;
        }

        return context.User.Identity?.IsAuthenticated != true;
    }

    private static bool HasTenantAccess(ClaimsPrincipal user, ITenantContext? tenantContext)
    {
        var userTenants = user.FindAll(UserConstants.TenantsClaimType)
            .Select(GetClaimValue)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var tenantName = tenantContext?.Name;
        var hasTenantName = !string.IsNullOrWhiteSpace(tenantName);

        return hasTenantName && userTenants.Contains(tenantName!);
    }

    private ForbiddenException CreateForbiddenException(HttpContext context, ITenantContext? tenantContext)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "unknown";
        var tenantName = tenantContext?.Name ?? "unknown";
        _logger.LogTenantAccessForbidden(userId, tenantName);

        return new ForbiddenException("Access to tenant is forbidden.");
    }

    private static string GetClaimValue(Claim claim) => claim.Value;
}
