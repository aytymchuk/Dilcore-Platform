namespace Dilcore.Tenancy.Actors.Abstractions;

/// <summary>
/// Command to change a tenant's name and description.
/// </summary>
[GenerateSerializer]
public sealed record UpdateTenantGrainCommand
{
    [Id(0)]
    public required string DisplayName { get; init; }

    [Id(1)]
    public string? Description { get; init; }

    [Id(2)]
    public required long ETag { get; init; }
}