using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class BffAccessTests : BffApiTestBase
{
    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_WithoutSession_ReturnsUnauthorizedWithoutRedirect(BffOperation operation)
    {
        // Arrange
        using var anonymous = new SignInHost(SetApiAddress);
        using var spa = anonymous.CreateSpaClient();

        // Act
        using var response = await spa.SendAsync(operation.ToRequest());

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        response.Headers.Location.ShouldBeNull();
        Api.Requests.ShouldBeEmpty();
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_WithoutCsrfHeader_ReturnsForbidden(BffOperation operation)
    {
        // Arrange
        using var request = operation.ToRequest();
        request.Headers.Add("Sec-Fetch-Site", "same-origin");

        // Act
        using var response = await Host.Client.SendAsync(request);

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
        Api.Requests.ShouldBeEmpty();
    }

    [TestCase("cross-site")]
    [TestCase("same-site")]
    [TestCase("none")]
    [TestCase(null)]
    public async Task Get_FromAnotherSite_ReturnsForbidden(string? site)
    {
        // Act
        using var response = await Host.SendAsync("/bff/profile", site, csrf: true);

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
        Api.Requests.ShouldBeEmpty();
    }

    [TestCase("cross-site", HttpStatusCode.Forbidden)]
    [TestCase("same-origin", HttpStatusCode.Unauthorized)]
    public async Task Post_UnreadableBodyWithoutSession_ChecksAccessFirst(string site, HttpStatusCode expected)
    {
        // Arrange
        using var anonymous = new SignInHost(SetApiAddress);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/bff/workspaces");
        request.Headers.Add("Sec-Fetch-Site", site);
        request.Headers.Add("X-CSRF", "1");
        request.Content = new StringContent("{", Encoding.UTF8, "application/json");

        // Act
        using var response = await anonymous.Client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [TestCase("/api")]
    [TestCase("/api/users/me")]
    [TestCase("/api/tenants")]
    [TestCase("/api/tenants/current")]
    [TestCase("/bff/unknown")]
    public async Task Get_PathWithoutAnEndpoint_ReturnsNotFound(string path)
    {
        // Act
        using var response = await Spa.GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Get_ApiPathInDevelopment_IsNotForwardedToTheDevServer()
    {
        // Arrange
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(TestEnvironments.Development, devServer.Url);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // Act
        using var response = await client.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private void SetApiAddress(BffFactory factory) => factory.Settings[BaseUrlKey] = Api.Url;
}