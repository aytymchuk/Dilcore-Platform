namespace Dilcore.Identity.Core.Features.GetPermissions;

/// <summary>
/// Query for the current user's permissions in the current tenant.
/// </summary>
public record GetCurrentUserPermissionsQuery : IQuery<CurrentUserPermissions>;