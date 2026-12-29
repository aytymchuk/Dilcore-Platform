using Dilcore.Tenancy.Contracts.Tenants;

namespace Dilcore.WebApp.Bff.Features.Tenancy.CreateWorkspace;

internal sealed record CreatedWorkspaceResponse(string SystemName)
{
    public static CreatedWorkspaceResponse From(TenantDto tenant) => new(tenant.SystemName);
}