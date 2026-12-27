namespace Dilcore.WebApp.Bff.Tests;

internal sealed class AdjustableTimeProvider : TimeProvider
{
    private TimeSpan _offset;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;

    public void Advance(TimeSpan time) => _offset += time;
}