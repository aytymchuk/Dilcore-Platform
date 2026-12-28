using Dilcore.Authentication.Abstractions;
using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Identity.Core.Features.GetPermissions;

/// <summary>
/// Reads the permissions that authentication resolved for the current tenant.
/// </summary>
public sealed class GetCurrentUserPermissionsHandler
    : IQueryHandler<GetCurrentUserPermissionsQuery, CurrentUserPermissions>
{
    private readonly IUserContext _userContext;
    private readonly ITenantContext _tenantContext;

    public GetCurrentUserPermissionsHandler(IUserContext userContext, ITenantContext tenantContext)
    {
        _userContext = userContext;
        _tenantContext = tenantContext;
    }

    public Task<Result<CurrentUserPermissions>> Handle(
        GetCurrentUserPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        var tenant = _tenantContext.Name ?? string.Empty;
        var permissions = _userContext.Permissions.ToArray();
        var answer = new CurrentUserPermissions(tenant, permissions);

        return Task.FromResult(Result.Ok(answer));
    }
}