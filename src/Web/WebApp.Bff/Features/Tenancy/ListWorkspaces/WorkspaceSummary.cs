using Dilcore.Tenancy.Contracts.Tenants;

namespace Dilcore.WebApp.Bff.Features.Tenancy.ListWorkspaces;

internal sealed record WorkspaceSummary(string Name, string SystemName, string? Description)
{
    public static WorkspaceSummary From(TenantDto tenant) => new(tenant.Name, tenant.SystemName, tenant.Description);

    public static IReadOnlyList<WorkspaceSummary> FromList(IReadOnlyList<TenantDto> tenants) =>
        tenants.Select(From).ToList();
}