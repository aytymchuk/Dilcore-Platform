namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Holds a caller until the test opens the gate, and tells the test that it arrived.</summary>
internal sealed class TestGate
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Arrived => _arrived.Task.WaitAsync(Timeout);

    public Task PassAsync()
    {
        _arrived.TrySetResult();

        return _open.Task.WaitAsync(Timeout);
    }

    public void Open() => _open.TrySetResult();
}