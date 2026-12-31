namespace Dilcore.Data.Actors.Tests;

internal sealed class DelegatingTimeProvider : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => DataActorsTestStore.Clock.GetUtcNow();
}