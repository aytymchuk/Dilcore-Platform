using System.Text.Json;
using Dilcore.Extensions.OpenApi;
using Dilcore.Extensions.OpenApi.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Dilcore.WebApi.Tests;

[TestFixture]
public class OpenApiDocumentationTests
{
    [Test]
    public async Task OpenApiDocument_WithOAuthUrls_ContainsOAuth2Scheme()
    {
        // Arrange
        await using var app = await StartAppAsync(ApplyOAuthSettings);
        using var client = CreateClient(app);

        // Act
        using var document = await ReadOpenApiAsync(client);

        // Assert
        AssertOAuth2Scheme(document);
    }

    [Test]
    public async Task OpenApiDocument_WithoutOAuthUrls_ContainsOnlyBearerScheme()
    {
        // Arrange
        await using var app = await StartAppAsync(ApplyBearerOnlySettings);
        using var client = CreateClient(app);

        // Act
        using var document = await ReadOpenApiAsync(client);

        // Assert
        AssertBearerOnly(document);
    }

    private static async Task<WebApplication> StartAppAsync(Action<OpenApiSettings> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddOpenApiDocumentation(configure);
        var app = builder.Build();
        app.UseOpenApiDocumentation();
        await app.StartAsync();
        return app;
    }

    private static HttpClient CreateClient(WebApplication app)
    {
        return new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
    }

    private static async Task<JsonDocument> ReadOpenApiAsync(HttpClient client)
    {
        var json = await client.GetStringAsync("/openapi/v1.json");
        return JsonDocument.Parse(json);
    }

    private static void ApplyOAuthSettings(OpenApiSettings options)
    {
        options.Name = "Test API";
        options.Authentication = new OpenApiAuthenticationSettings
        {
            AuthorizationUrl = "https://clerk.example.com/oauth/authorize",
            TokenUrl = "https://clerk.example.com/oauth/token"
        };
    }

    private static void ApplyBearerOnlySettings(OpenApiSettings options)
    {
        options.Name = "Test API";
    }

    private static void AssertOAuth2Scheme(JsonDocument document)
    {
        var schemes = document.RootElement.GetProperty("components").GetProperty("securitySchemes");
        schemes.TryGetProperty(OpenApiSecurityConstants.OAuth2SchemeName, out var oauth2).ShouldBeTrue();
        var flow = oauth2.GetProperty("flows").GetProperty("authorizationCode");
        flow.GetProperty("authorizationUrl").GetString().ShouldBe("https://clerk.example.com/oauth/authorize");
        flow.GetProperty("tokenUrl").GetString().ShouldBe("https://clerk.example.com/oauth/token");
        schemes.TryGetProperty(OpenApiSecurityConstants.BearerSchemeName, out _).ShouldBeTrue();
    }

    private static void AssertBearerOnly(JsonDocument document)
    {
        var schemes = document.RootElement.GetProperty("components").GetProperty("securitySchemes");
        schemes.TryGetProperty(OpenApiSecurityConstants.BearerSchemeName, out _).ShouldBeTrue();
        schemes.TryGetProperty(OpenApiSecurityConstants.OAuth2SchemeName, out _).ShouldBeFalse();
        schemes.TryGetProperty("auth0", out _).ShouldBeFalse();
    }
}