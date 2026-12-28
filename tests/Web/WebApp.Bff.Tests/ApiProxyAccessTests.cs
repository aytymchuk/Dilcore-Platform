using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class ApiProxyAccessTests : ApiProxyTestBase
{
    [TestCase("cross-site", true)]
    [TestCase("same-site", true)]
    [TestCase("none", true)]
    [TestCase(null, true)]
    [TestCase("same-origin", false)]
    public async Task Get_NotFromTheSpa_ReturnsForbidden(string? site, bool csrf)
    {
        // Act
        using var response = await Host.SendAsync("/api/users/me", site, csrf);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Post_WithoutCsrfHeader_ReturnsForbidden()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tenants");
        request.Headers.Add("Sec-Fetch-Site", "same-origin");

        // Act
        using var response = await Host.Client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        Api.Requests.ShouldBeEmpty();
    }

    [TestCase("/api/users/me")]
    [TestCase("/api/tenants")]
    public async Task Get_WithoutSession_ReturnsUnauthorizedWithoutRedirect(string path)
    {
        // Arrange
        using var anonymous = new SignInHost(SetApiAddress);

        // Act
        using var response = await anonymous.SendAsync(path, csrf: true);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        response.Headers.Location.ShouldBeNull();
        Api.Requests.ShouldBeEmpty();
    }

    [TestCase("/api")]
    [TestCase("/api/blueprints/entity-definitions")]
    [TestCase("/api/usersx")]
    [TestCase("/api/health")]
    public async Task Get_OtherApiPath_ReturnsNotFound(string path)
    {
        // Act
        using var response = await Spa.GetAsync(new Uri("https://localhost" + path));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Get_InDevelopment_IsNotForwardedToTheDevServer()
    {
        // Arrange
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(TestEnvironments.Development, devServer.Url);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // Act
        using var response = await client.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private void SetApiAddress(BffFactory factory) => factory.Settings[BaseUrlKey] = Api.Url;

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("errorCode").GetString().ShouldBe(code);
        problem.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
    }
}