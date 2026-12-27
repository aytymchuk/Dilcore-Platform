using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;

namespace Dilcore.WebApp.Bff.Authentication;

/// <summary>Keeps each session, with its tokens, on the server. The cookie holds only its key.</summary>
internal sealed class EncryptedTicketStore : ITicketStore
{
    private readonly IDistributedCache _cache;
    private readonly IDataProtector _protector;
    private readonly SessionLocks _locks;

    public EncryptedTicketStore(IDistributedCache cache, IDataProtectionProvider protection, SessionLocks locks)
    {
        _cache = cache;
        _protector = protection.CreateProtector(AuthenticationConstants.TicketProtectionPurpose);
        _locks = locks;
    }

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = AuthenticationConstants.SessionCachePrefix + Guid.NewGuid().ToString("N");
        await WriteAsync(key, ticket);

        return key;
    }

    // A repeated sign-in reuses the key, so it must not run into a refresh of the earlier session.
    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        using var held = await _locks.AcquireAsync(key);
        await WriteAsync(key, ticket);
    }

    /// <summary>Writes a session that is new, or whose lock the caller already holds.</summary>
    public Task WriteAsync(string key, AuthenticationTicket ticket)
    {
        ticket.Properties.Items[AuthenticationConstants.SessionKeyItem] = key;
        var bytes = _protector.Protect(TicketSerializer.Default.Serialize(ticket));
        var options = new DistributedCacheEntryOptions { AbsoluteExpiration = ticket.Properties.ExpiresUtc };

        return _cache.SetAsync(key, bytes, options);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var bytes = await _cache.GetAsync(key);

        return bytes is null ? null : TicketSerializer.Default.Deserialize(_protector.Unprotect(bytes));
    }

    public async Task RemoveAsync(string key)
    {
        using var held = await _locks.AcquireAsync(key);
        await DeleteAsync(key);
    }

    /// <summary>Removes a session whose lock the caller already holds.</summary>
    public Task DeleteAsync(string key) => _cache.RemoveAsync(key);
}