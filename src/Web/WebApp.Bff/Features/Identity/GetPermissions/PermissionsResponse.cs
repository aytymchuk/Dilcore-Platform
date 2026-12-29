using Dilcore.Identity.Contracts.Permissions;

namespace Dilcore.WebApp.Bff.Features.Identity.GetPermissions;

internal sealed record PermissionsResponse(string Tenant, IReadOnlyList<string> Permissions)
{
    public static PermissionsResponse From(UserPermissionsDto answer) => new(answer.Tenant, answer.Permissions);
}