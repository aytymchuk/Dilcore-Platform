using Microsoft.AspNetCore.WebUtilities;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class LogoutTests : SignInTestBase
{
    [Test]
    public async Task Logout_SignedIn_EndsBffSessionAndSendsClerkNoIdToken()
    {
        // Arrange
        await SignInAndConfirmAsync();

        // Act
        using var response = await Host.SendAsync("/bff/logout");
        using var session = await Host.GetSessionAsync();

        // Assert
        var location = response.Headers.Location!;
        location.GetLeftPart(UriPartial.Path).ShouldBe(FakeClerk.EndSessionEndpoint);
        var query = QueryHelpers.ParseQuery(location.Query);
        query.ShouldNotContainKey("id_token_hint");
        query["client_id"].ToString().ShouldBe(ClerkTestSettings.ClientId);
        query["post_logout_redirect_uri"].ToString().ShouldBe("https://localhost/signout-callback-oidc");
        session.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        Host.Cache.Entries.ShouldBeEmpty();
    }

    [Test]
    public async Task SignOutCallback_ReturnsToTheApp()
    {
        // Arrange
        using var signIn = await Host.SignInAsync();
        using var logout = await Host.SendAsync("/bff/logout");
        var state = QueryHelpers.ParseQuery(logout.Headers.Location!.Query)["state"].ToString();

        // Act
        using var response = await Host.SendAsync(
            $"/signout-callback-oidc?state={Uri.EscapeDataString(state)}", "cross-site");

        // Assert
        response.Headers.Location!.ToString().ShouldBe("/");
    }

    [TestCase("/signout-callback-oidc")]
    [TestCase("/signout-callback-oidc?state=unreadable")]
    public async Task SignOutCallback_WithoutReadableState_ReturnsToTheApp(string path)
    {
        // Act
        using var response = await Host.SendAsync(path, "cross-site");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldBe("/");
    }

    [Test]
    public async Task Logout_WithoutSession_StillSendsClerkTheClient()
    {
        // Act
        using var response = await Host.SendAsync("/bff/logout");

        // Assert
        var location = response.Headers.Location!;
        location.GetLeftPart(UriPartial.Path).ShouldBe(FakeClerk.EndSessionEndpoint);
        var query = QueryHelpers.ParseQuery(location.Query);
        query["client_id"].ToString().ShouldBe(ClerkTestSettings.ClientId);
        query.ShouldNotContainKey("id_token_hint");
    }

    // Without this, a failed sign-in would also leave no ID token to send.
    private async Task SignInAndConfirmAsync()
    {
        using var signIn = await Host.SignInAsync();
        using var session = await Host.GetSessionAsync();

        session.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}