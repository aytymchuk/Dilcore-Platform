namespace Dilcore.Blueprints.Actors;

/// <summary>Who holds the lock. A holder that stops renewing it loses it when the lease runs out.</summary>
internal class ModelLease
{
    internal static readonly TimeSpan Duration = TimeSpan.FromMinutes(2);

    private readonly TimeProvider _timeProvider;
    private Guid? _holder;
    private DateTimeOffset _expiresAt;

    public ModelLease(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public bool TryAcquire(Guid holder)
    {
        var now = _timeProvider.GetUtcNow();
        var isHeld = _holder is not null && now < _expiresAt;
        if (isHeld)
        {
            return _holder == holder;
        }

        _holder = holder;
        _expiresAt = now + Duration;
        return true;
    }

    /// <summary>Extends the lease. Does nothing once another holder has the lock.</summary>
    public void Renew(Guid holder)
    {
        if (_holder == holder)
        {
            _expiresAt = _timeProvider.GetUtcNow() + Duration;
        }
    }

    public void Release(Guid holder)
    {
        if (_holder == holder)
        {
            _holder = null;
        }
    }
}