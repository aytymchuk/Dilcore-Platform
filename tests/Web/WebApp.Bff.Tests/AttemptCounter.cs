namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Counts attempts across the handlers that the factory creates.</summary>
internal sealed class AttemptCounter
{
    private int _count;

    public int Count => _count;

    public int Next() => Interlocked.Increment(ref _count);

    public void Reset() => _count = 0;
}