namespace Dilcore.Tenancy.Actors.Abstractions;

/// <summary>
/// Represents a tenant entity in the Orleans actor system.
/// Grain key is the tenant name from ITenantContext.Name.
/// </summary>
public interface ITenantGrain : IGrainWithStringKey
{
    /// <summary>
    /// Creates a new tenant with the provided information.
    /// The grain key becomes the system name (lower kebab-case).
    /// </summary>
    /// <param name="command">The creation command containing display name and description.</param>
    /// <returns>The created tenant details or a failure result.</returns>
    Task<TenantCreationResult> CreateAsync(CreateTenantGrainCommand command);

    /// <summary>
    /// Gets the tenant details.
    /// </summary>
    /// <returns>The tenant details, or null if not created.</returns>
    Task<TenantDto?> GetAsync();

    /// <summary>
    /// Changes the name and description. The system name never changes.
    /// </summary>
    /// <param name="command">The new values and the version they are based on.</param>
    /// <returns>The changed tenant, or why it was not changed.</returns>
    Task<TenantUpdateResult> UpdateAsync(UpdateTenantGrainCommand command);
}