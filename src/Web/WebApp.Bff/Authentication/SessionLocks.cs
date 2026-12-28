namespace Dilcore.WebApp.Bff.Authentication;

/// <summary>
/// One lock per session, so that a session is refreshed once and a sign-out is not undone.
/// The locks are local to the process, which is enough for one replica with sessions in memory.
/// </summary>
internal sealed class SessionLocks
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, SessionLock> _locks = [];

    public async Task<IDisposable> AcquireAsync(string key)
    {
        var sessionLock = Join(key);
        await sessionLock.Semaphore.WaitAsync();

        return new SessionLockHandle(this, key, sessionLock);
    }

    public void Release(string key, SessionLock sessionLock)
    {
        sessionLock.Semaphore.Release();
        lock (_gate)
        {
            Leave(key, sessionLock);
        }
    }

    private SessionLock Join(string key)
    {
        lock (_gate)
        {
            var sessionLock = _locks.GetValueOrDefault(key) ?? new SessionLock();
            _locks[key] = sessionLock;
            sessionLock.Users++;

            return sessionLock;
        }
    }

    private void Leave(string key, SessionLock sessionLock)
    {
        sessionLock.Users--;
        if (sessionLock.Users == 0)
        {
            _locks.Remove(key);
        }
    }
}