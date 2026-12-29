namespace Dilcore.Tenancy.Actors.Abstractions;

/// <summary>
/// Result of a tenant update. <see cref="Tenant"/> is set when it was updated.
/// </summary>
[GenerateSerializer]
public sealed record TenantUpdateResult
{
    [Id(0)]
    public required TenantUpdateStatus Status { get; init; }

    [Id(1)]
    public TenantDto? Tenant { get; init; }
}