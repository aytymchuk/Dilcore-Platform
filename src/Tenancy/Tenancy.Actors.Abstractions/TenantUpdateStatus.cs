namespace Dilcore.Tenancy.Actors.Abstractions;

[GenerateSerializer]
public enum TenantUpdateStatus
{
    Updated,

    /// <summary>The tenant was changed after the version the command names.</summary>
    Outdated,

    NotFound
}