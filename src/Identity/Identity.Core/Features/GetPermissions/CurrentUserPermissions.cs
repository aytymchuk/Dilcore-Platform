namespace Dilcore.Identity.Core.Features.GetPermissions;

public record CurrentUserPermissions(string Tenant, IReadOnlyList<string> Permissions);