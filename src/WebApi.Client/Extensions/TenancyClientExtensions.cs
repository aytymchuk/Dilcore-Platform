using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.Tenancy.Contracts.Tenants.Update;
using Dilcore.WebApi.Client.Clients;
using FluentResults;

namespace Dilcore.WebApi.Client.Extensions;

/// <summary>
/// Extension methods for ITenancyClient that provide Result-based error handling.
/// </summary>
public static class TenancyClientExtensions
{
    /// <summary>
    /// Safely creates a new tenant, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The tenancy client.</param>
    /// <param name="request">Tenant creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the created tenant details or error information with ProblemDetails.</returns>
    public static Task<Result<TenantDto>> SafeCreateTenantAsync(
        this ITenancyClient client,
        CreateTenantDto request,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(CreateAsync);

        Task<TenantDto> CreateAsync() => client.CreateTenantAsync(request, cancellationToken);
    }

    /// <summary>
    /// Safely gets the current tenant, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The tenancy client.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the current tenant details or error information with ProblemDetails.</returns>
    public static Task<Result<TenantDto>> SafeGetTenantAsync(
        this ITenancyClient client,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(GetAsync);

        Task<TenantDto> GetAsync() => client.GetTenantAsync(cancellationToken);
    }

    /// <summary>
    /// Safely gets the list of tenants, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The tenancy client.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the tenant list or error information with ProblemDetails.</returns>
    public static Task<Result<IReadOnlyList<TenantDto>>> SafeGetTenantsListAsync(
        this ITenancyClient client,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(GetListAsync);

        Task<IReadOnlyList<TenantDto>> GetListAsync() => client.GetTenantsListAsync(cancellationToken);
    }

    /// <summary>
    /// Safely changes the current tenant, returning a Result instead of throwing exceptions.
    /// </summary>
    /// <param name="client">The tenancy client.</param>
    /// <param name="request">The new values and the version they are based on.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result containing the changed tenant details or error information with ProblemDetails.</returns>
    public static Task<Result<TenantDto>> SafeUpdateTenantAsync(
        this ITenancyClient client,
        UpdateTenantDto request,
        CancellationToken cancellationToken = default)
    {
        return SafeApiInvoker.InvokeAsync(UpdateAsync);

        Task<TenantDto> UpdateAsync() => client.UpdateTenantAsync(request, cancellationToken);
    }
}