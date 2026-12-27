using System.Globalization;
using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Dilcore.WebApp.Bff.Authentication;

/// <summary>
/// Replaces an expired access token once, also when several requests arrive together.
/// When that fails the session ends, and the user signs in again.
/// </summary>
internal sealed class SessionTokenRefresher(
    EncryptedTicketStore store,
    SessionLocks locks,
    ClerkTokenClient tokenClient,
    TimeProvider time)
{
    public async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (IsCurrent(context.Properties))
        {
            return;
        }

        var key = context.Properties.Items[AuthenticationConstants.SessionKeyItem]!;
        var current = await GetCurrentAsync(key);
        if (current is null)
        {
            context.RejectPrincipal();
            return;
        }

        context.Properties.StoreTokens(current.GetTokens());
    }

    private async Task<AuthenticationProperties?> GetCurrentAsync(string key)
    {
        using var held = await locks.AcquireAsync(key);

        // Another request may have refreshed or ended the session while this one waited.
        var ticket = await store.RetrieveAsync(key);
        if (ticket is null)
        {
            return null;
        }

        return IsCurrent(ticket.Properties) ? ticket.Properties : await RefreshAsync(key, ticket);
    }

    private async Task<AuthenticationProperties?> RefreshAsync(string key, AuthenticationTicket ticket)
    {
        var refreshToken = ticket.Properties.GetTokenValue(AuthenticationConstants.RefreshToken);
        var tokens = string.IsNullOrEmpty(refreshToken) ? null : await tokenClient.RefreshAsync(refreshToken);
        if (tokens is null)
        {
            await store.DeleteAsync(key);
            return null;
        }

        Apply(ticket.Properties, tokens);
        await store.RenewAsync(key, ticket);

        return ticket.Properties;
    }

    private void Apply(AuthenticationProperties properties, TokenResponse tokens)
    {
        var expiresAt = time.GetUtcNow().AddSeconds(tokens.ExpiresIn);
        properties.UpdateTokenValue(AuthenticationConstants.AccessToken, tokens.AccessToken!);
        properties.UpdateTokenValue(AuthenticationConstants.ExpiresAt, expiresAt.ToString("o", CultureInfo.InvariantCulture));

        UpdateWhenReturned(properties, AuthenticationConstants.RefreshToken, tokens.RefreshToken);
        UpdateWhenReturned(properties, AuthenticationConstants.IdToken, tokens.IdToken);
    }

    private static void UpdateWhenReturned(AuthenticationProperties properties, string name, string? value)
    {
        if (value is { Length: > 0 })
        {
            properties.UpdateTokenValue(name, value);
        }
    }

    // A session without an expiry time has nothing to refresh.
    private bool IsCurrent(AuthenticationProperties properties)
    {
        var value = properties.GetTokenValue(AuthenticationConstants.ExpiresAt);
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, out var expiresAt))
        {
            return time.GetUtcNow() < expiresAt - AuthenticationConstants.RefreshMargin;
        }

        return true;
    }
}