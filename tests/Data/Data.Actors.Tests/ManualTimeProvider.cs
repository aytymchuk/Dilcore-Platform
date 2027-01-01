namespace Dilcore.Data.Actors.Tests;

public class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 5, 1, 12, 0, 0, 456, 789, TimeSpan.Zero);

    public void SetUtcNow(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}