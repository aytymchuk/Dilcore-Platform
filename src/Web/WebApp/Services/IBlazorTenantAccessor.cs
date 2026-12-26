namespace Dilcore.WebApp.Services;

/// <summary>
/// Provides access to the current tenant name within a Blazor circuit.
/// </summary>
public interface IBlazorTenantAccessor
{
    string? TenantName { get; set; }
}
