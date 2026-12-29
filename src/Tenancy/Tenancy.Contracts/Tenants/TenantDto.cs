using System.Text.Json.Serialization;

namespace Dilcore.Tenancy.Contracts.Tenants;

/// <summary>
/// Data transfer object for tenant information.
/// </summary>
public class TenantDto
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the human-readable display name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the unique system name (lower kebab-case identifier).
    /// </summary>
    public string SystemName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional description of the tenant.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier for the tenant's storage.
    /// </summary>
    /// <remarks>Internal to the platform, so it is never sent to a caller.</remarks>
    [JsonIgnore]
    public string StorageIdentifier { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets when the tenant was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the version of the tenant. A change has to name the version it is based on.
    /// </summary>
    /// <remarks>Sent as text, because a browser cannot hold every 64-bit number.</remarks>
    [JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    public long ETag { get; set; }
}