using Microsoft.AspNetCore.Mvc.Testing;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SecurityHeadersTests
{
    private const string UnusedDevServerUrl = "http://127.0.0.1:1";
    private const string ContentSecurityPolicy =
        "default-src 'self'; style-src 'self' 'unsafe-inline'; object-src 'none'; " +
        "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    private static readonly Uri PublicAddress = new("https://app.example.com");

    [TestCase("/")]
    [TestCase(TestWebRoot.AssetPath)]
    [TestCase("/health")]
    [TestCase("/api/users/me")]
    public async Task Get_OutsideDevelopment_SetsSecurityHeaders(string path)
    {
        // Arrange
        using var webRoot = new TestWebRoot();
        await using var factory = new BffFactory(TestEnvironments.Testing, UnusedDevServerUrl, webRoot.Path);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = PublicAddress });

        // Act
        using var response = await client.GetAsync(path);

        // Assert
        Header(response, "Content-Security-Policy").ShouldBe(ContentSecurityPolicy);
        Header(response, "X-Content-Type-Options").ShouldBe("nosniff");
        Header(response, "Referrer-Policy").ShouldBe("strict-origin-when-cross-origin");
        Header(response, "Strict-Transport-Security").ShouldNotBeNull();
    }

    [Test]
    public async Task Get_InDevelopment_DoesNotSetContentSecurityPolicy()
    {
        // Arrange
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(TestEnvironments.Development, devServer.Url);
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/");

        // Assert
        response.Headers.Contains("Content-Security-Policy").ShouldBeFalse();
    }

    private static string? Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
    }
}