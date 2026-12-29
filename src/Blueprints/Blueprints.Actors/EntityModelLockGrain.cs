namespace Dilcore.Blueprints.Actors;

public class EntityModelLockGrain : Grain, IEntityModelLockGrain
{
    private readonly ModelLease _lease;

    public EntityModelLockGrain(TimeProvider timeProvider)
    {
        _lease = new ModelLease(timeProvider);
    }

    public Task<bool> TryAcquireAsync(Guid holder) => Task.FromResult(_lease.TryAcquire(holder));

    public Task RenewAsync(Guid holder)
    {
        _lease.Renew(holder);
        return Task.CompletedTask;
    }

    public Task ReleaseAsync(Guid holder)
    {
        _lease.Release(holder);
        return Task.CompletedTask;
    }
}