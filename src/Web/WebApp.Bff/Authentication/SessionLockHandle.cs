namespace Dilcore.WebApp.Bff.Authentication;

internal sealed class SessionLockHandle(SessionLocks locks, string key, SessionLock sessionLock) : IDisposable
{
    public void Dispose() => locks.Release(key, sessionLock);
}