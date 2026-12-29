namespace Dilcore.Tenancy.Core.Features.Update;

/// <summary>
/// Command to change the current tenant.
/// PUT /tenants/current - Uses ITenantContext.Name as the grain key.
/// </summary>
/// <param name="Name">The human-readable display name.</param>
/// <param name="Description">Optional description of the tenant.</param>
/// <param name="ETag">The version of the tenant that the change is based on.</param>
public record UpdateTenantCommand(string Name, string? Description, long ETag) : ICommand<Tenant>;