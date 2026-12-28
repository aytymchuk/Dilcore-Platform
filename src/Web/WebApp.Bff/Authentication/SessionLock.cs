namespace Dilcore.WebApp.Bff.Authentication;

internal sealed class SessionLock
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);

    public int Users { get; set; }
}