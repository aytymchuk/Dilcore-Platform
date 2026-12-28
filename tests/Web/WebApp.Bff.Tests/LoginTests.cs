using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class LoginTests : SignInTestBase
{
    [Test]
    public async Task Login_RedirectsToClerkWithCodeAndPkce()
    {
        // Act
        var parameters = await Host.StartLoginAsync();

        // Assert
        parameters["client_id"].ShouldBe(ClerkTestSettings.ClientId);
        parameters["response_type"].ShouldBe(OpenIdConnectResponseType.Code);
        parameters["code_challenge_method"].ShouldBe("S256");
        parameters["resource"].ShouldBe(ClerkTestSettings.Audience);
        parameters["scope"].ShouldBe("openid profile email offline_access");
        parameters["redirect_uri"].ShouldBe("https://localhost/signin-oidc");
    }

    [Test]
    public async Task Callback_SendsSecretInTheRequestBody()
    {
        // Act
        using var response = await Host.SignInAsync();

        // Assert
        Host.Clerk.TokenRequests.Single()["client_secret"].ShouldBe(ClerkTestSettings.ClientSecret);
    }

    [TestCase("/bff/login", "/")]
    [TestCase("/bff/login?returnUrl=%2Fworkspaces%2Facme%3Ftab%3D1", "/workspaces/acme?tab=1")]
    [TestCase("/bff/login?returnUrl=https%3A%2F%2Fevil.example", "/")]
    [TestCase("/bff/login?returnUrl=%2F%2Fevil.example", "/")]
    [TestCase("/bff/login?returnUrl=%2F%5Cevil.example", "/")]
    [TestCase("/bff/login?returnUrl=workspaces", "/")]
    public async Task Callback_ReturnsToLocalPathOnly(string loginPath, string expected)
    {
        // Act
        using var response = await Host.SignInAsync(loginPath);

        // Assert
        response.Headers.Location!.ToString().ShouldBe(expected);
    }

    [TestCase("access_denied")]
    [TestCase("server_error")]
    public async Task Callback_WhenClerkReportsAnError_ShowsFailurePage(string error)
    {
        // Arrange
        var parameters = await Host.StartLoginAsync();
        var state = Uri.EscapeDataString(parameters["state"]);

        // Act
        using var response = await Host.SendAsync($"/signin-oidc?error={error}&state={state}", "cross-site");

        // Assert
        response.Headers.Location!.ToString().ShouldBe("/login-failed");
    }

    [Test]
    public async Task Callback_WithoutStartedLogin_ShowsFailurePage()
    {
        // Act
        using var response = await Host.SendAsync("/signin-oidc?code=x&state=forged", "cross-site");

        // Assert
        response.Headers.Location!.ToString().ShouldBe("/login-failed");
    }

    [Test]
    public async Task Login_WhenClerkCannotBeReached_ShowsFailurePage()
    {
        // Arrange
        Host.Clerk.Unreachable = true;

        // Act
        using var response = await Host.SendAsync("/bff/login");

        // Assert
        response.Headers.Location!.ToString().ShouldBe("/login-failed");
    }
}