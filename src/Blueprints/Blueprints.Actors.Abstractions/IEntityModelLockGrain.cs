namespace Dilcore.Blueprints.Actors.Abstractions;

/// <summary>
/// Lets one change to a tenant's model run at a time, so that what a change has checked still holds when it
/// saves. There is one per tenant, keyed by the tenant id.
/// </summary>
public interface IEntityModelLockGrain : IGrainWithStringKey
{
    /// <summary>False while another holder has the lock.</summary>
    Task<bool> TryAcquireAsync(Guid holder);

    /// <summary>Keeps the lock for a holder that is still working.</summary>
    Task RenewAsync(Guid holder);

    Task ReleaseAsync(Guid holder);
}