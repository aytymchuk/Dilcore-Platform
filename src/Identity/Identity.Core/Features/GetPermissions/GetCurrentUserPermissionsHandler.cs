using Dilcore.Authentication.Abstractions;
using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Identity.Core.Features.GetPermissions;

/// <summary>
/// Reads the permissions that authentication resolved for the current tenant.
/// </summary>
public sealed class GetCurrentUserPermissionsHandler
    : IQueryHandler<GetCurrentUserPermissionsQuery, CurrentUserPermissions>
{
    private readonly IUserContextResolver _userContextResolver;
    private readonly ITenantContextResolver _tenantContextResolver;

    public GetCurrentUserPermissionsHandler(
        IUserContextResolver userContextResolver,
        ITenantContextResolver tenantContextResolver)
    {
        _userContextResolver = userContextResolver;
        _tenantContextResolver = tenantContextResolver;
    }

    public Task<Result<CurrentUserPermissions>> Handle(
        GetCurrentUserPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var tenant = _tenantContextResolver.Resolve().Name;
        var permissions = _userContextResolver.Resolve().Permissions.ToArray();
        var answer = new CurrentUserPermissions(tenant ?? string.Empty, permissions);

        return Task.FromResult(Result.Ok(answer));
    }
}