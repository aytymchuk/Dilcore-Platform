using System.Net.Http;
using Dilcore.Extensions.OpenApi.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Dilcore.Extensions.Scalar.Tests;

[TestFixture]
public class ScalarDocumentationPageTests
{
    [Test]
    public async Task UseScalarDocumentation_WithAuthentication_ContainsClientIdPkceAndResource()
    {
        // Arrange
        await using var app = await StartAuthenticatedAppAsync();
        using var client = CreateClient(app);

        // Act
        var html = await client.GetStringAsync(ScalarConstants.Endpoint);

        // Assert
        html.ShouldContain("docs-client-id");
        html.ShouldContain("SHA-256");
        html.ShouldContain("\"x-scalar-security-query\":{\"resource\":\"https://api.example.com\"}");
        html.ShouldContain("\"x-scalar-security-body\":{\"resource\":\"https://api.example.com\"}");
        html.ShouldNotContain("test-client-secret");
        html.ShouldNotContain("clientSecret");
    }

    [Test]
    public async Task UseScalarDocumentation_WithoutAuthentication_OmitsOAuthClient()
    {
        // Arrange
        await using var app = await StartBearerOnlyAppAsync();
        using var client = CreateClient(app);

        // Act
        var html = await client.GetStringAsync(ScalarConstants.Endpoint);

        // Assert
        html.ShouldNotContain("docs-client-id");
        html.ShouldContain(OpenApiSecurityConstants.BearerSchemeName);
    }

    private static async Task<WebApplication> StartAuthenticatedAppAsync()
    {
        var app = CreateApp();
        app.UseScalarDocumentation(ApplyAuthentication);
        await app.StartAsync();
        return app;
    }

    private static async Task<WebApplication> StartBearerOnlyAppAsync()
    {
        var app = CreateApp();
        app.UseScalarDocumentation();
        await app.StartAsync();
        return app;
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddOpenApi();
        var app = builder.Build();
        app.MapOpenApi();
        return app;
    }

    private static HttpClient CreateClient(WebApplication app)
    {
        return new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
    }

    private static void ApplyAuthentication(ScalarSettings settings)
    {
        settings.Authentication = new ScalarAuthenticationSettings
        {
            ClientId = "docs-client-id",
            Audience = "https://api.example.com",
            Scopes = ["openid", "profile", "email"]
        };
    }
}