using System.Text.Json.Serialization;
using Dilcore.Tenancy.Contracts.Tenants;

namespace Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;

/// <param name="ETag">Sent as text, because a browser cannot hold every 64-bit number.</param>
internal sealed record WorkspaceResponse(
    string Name,
    string SystemName,
    string? Description,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long ETag)
{
    public static WorkspaceResponse From(TenantDto tenant) =>
        new(tenant.Name, tenant.SystemName, tenant.Description, tenant.ETag);
}