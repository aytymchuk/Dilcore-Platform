using Microsoft.AspNetCore.WebUtilities;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class LogoutTests : SignInTestBase
{
    [Test]
    public async Task Logout_EndsBffSessionAndSendsClerkTheClient()
    {
        // Arrange
        using var signIn = await Host.SignInAsync();

        // Act
        using var response = await Host.SendAsync("/bff/logout");
        using var session = await Host.GetSessionAsync();

        // Assert
        var location = response.Headers.Location!;
        location.GetLeftPart(UriPartial.Path).ShouldBe(FakeClerk.EndSessionEndpoint);
        var query = QueryHelpers.ParseQuery(location.Query);
        query["id_token_hint"].ToString().ShouldNotBeEmpty();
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
}