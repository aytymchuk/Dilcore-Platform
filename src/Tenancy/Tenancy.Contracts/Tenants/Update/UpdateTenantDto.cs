using System.Text.Json.Serialization;

namespace Dilcore.Tenancy.Contracts.Tenants.Update;

/// <summary>
/// Data transfer object for changing the current tenant.
/// </summary>
public class UpdateTenantDto
{
    /// <summary>
    /// Gets or sets the human-readable display name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional description of the tenant.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the version of the tenant that the change is based on.
    /// </summary>
    /// <remarks>Sent as text, because a browser cannot hold every 64-bit number.</remarks>
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public long ETag { get; set; }
}