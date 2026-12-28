using System.Text;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SessionCookieTests : SignInTestBase
{
    [Test]
    public async Task SignIn_SetsHostCookieThatScriptsCannotRead()
    {
        // Act
        using var response = await Host.SignInAsync();

        // Assert
        var cookie = response.Headers.GetValues("Set-Cookie")
            .Single(IsSessionCookie)
            .ToLowerInvariant();
        cookie.ShouldContain("httponly");
        cookie.ShouldContain("secure");
        cookie.ShouldContain("samesite=lax");
        cookie.ShouldContain("path=/");
        cookie.ShouldNotContain("domain=");
    }

    [Test]
    public async Task SignIn_StoresTokensEncryptedOnTheServer()
    {
        // Act
        using var response = await Host.SignInAsync();

        // Assert
        var stored = Encoding.UTF8.GetString(Host.Cache.Entries.Values.Single());
        stored.ShouldNotContain("access-token");
        stored.ShouldNotContain("refresh-token");
        stored.ShouldNotContain("ada@example.com");
    }

    private static bool IsSessionCookie(string cookie) =>
        cookie.StartsWith(SignInHost.SessionCookie + "=", StringComparison.Ordinal);
}