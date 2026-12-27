using System.Text.Json;
using Dilcore.Extensions.OpenApi.Abstractions;
using Dilcore.Extensions.Scalar;
using Dilcore.WebApi.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Dilcore.WebApi.Tests;

[TestFixture]
public class ApiDocumentationTests
{
    private const string ApplicationName = "Test API";
    private const string ClerkAuthority = "https://clerk.example.com";
    private const string ClerkAudience = "https://api.example.com";
    private const string DocsClientId = "docs-client-id";
    private const string AuthorizeUrl = "https://clerk.example.com/oauth/authorize";
    private const string TokenUrl = "https://clerk.example.com/oauth/token";
    private const string OpenApiPath = "/openapi/v1.json";

    [Test]
    public async Task UseApiDocumentation_ClerkDocsConfigured_MapsClientIdResourceAndOAuthUrls()
    {
        // Arrange
        await using var app = await StartAppAsync(CreateClerkDocsConfiguration());
        using var client = CreateClient(app);

        // Act
        var html = await client.GetStringAsync(ScalarConstants.Endpoint);
        using var document = await ReadOpenApiAsync(client);

        // Assert
        AssertClerkDocs(html, document);
    }

    [Test]
    public async Task UseApiDocumentation_ClerkWithoutDocsClientId_UsesBearerOnly()
    {
        // Arrange
        await using var app = await StartAppAsync(CreateClerkWithoutDocsClientConfiguration());
        using var client = CreateClient(app);

        // Act
        var html = await client.GetStringAsync(ScalarConstants.Endpoint);
        using var document = await ReadOpenApiAsync(client);

        // Assert
        AssertBearerOnly(html, document);
    }

    [Test]
    public async Task UseApiDocumentation_Auth0Only_UsesBearerOnly()
    {
        // Arrange
        await using var app = await StartAppAsync(CreateAuth0OnlyConfiguration());
        using var client = CreateClient(app);

        // Act
        var html = await client.GetStringAsync(ScalarConstants.Endpoint);
        using var document = await ReadOpenApiAsync(client);

        // Assert
        AssertBearerOnly(html, document);
    }

    private static async Task<WebApplication> StartAppAsync(Dictionary<string, string?> configuration)
    {
        var builder = WebApplication.CreateBuilder();
        UseOnlyTestConfiguration(builder, configuration);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddApiInfrastructure(builder.Configuration);
        var app = builder.Build();
        app.UseApiDocumentation();
        await app.StartAsync();
        return app;
    }

    private static void UseOnlyTestConfiguration(WebApplicationBuilder builder, Dictionary<string, string?> configuration)
    {
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(configuration);
    }

    private static HttpClient CreateClient(WebApplication app)
    {
        return new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
    }

    private static async Task<JsonDocument> ReadOpenApiAsync(HttpClient client)
    {
        var json = await client.GetStringAsync(OpenApiPath);
        return JsonDocument.Parse(json);
    }

    private static Dictionary<string, string?> CreateClerkDocsConfiguration()
    {
        var configuration = CreateClerkWithoutDocsClientConfiguration();
        configuration["AuthenticationSettings:Clerk:DocsClientId"] = DocsClientId;
        return configuration;
    }

    private static Dictionary<string, string?> CreateClerkWithoutDocsClientConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["ApplicationSettings:Name"] = ApplicationName,
            ["AuthenticationSettings:Clerk:Authority"] = ClerkAuthority,
            ["AuthenticationSettings:Clerk:Audience"] = ClerkAudience
        };
    }

    private static Dictionary<string, string?> CreateAuth0OnlyConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["ApplicationSettings:Name"] = ApplicationName,
            ["AuthenticationSettings:Auth0:Domain"] = "test.auth0.com",
            ["AuthenticationSettings:Auth0:Audience"] = "test-audience"
        };
    }

    private static void AssertClerkDocs(string html, JsonDocument document)
    {
        html.ShouldContain(DocsClientId);
        html.ShouldContain($"\"x-scalar-security-query\":{{\"resource\":\"{ClerkAudience}\"}}");
        html.ShouldContain($"\"x-scalar-security-body\":{{\"resource\":\"{ClerkAudience}\"}}");
        AssertOAuth2Scheme(document);
    }

    private static void AssertOAuth2Scheme(JsonDocument document)
    {
        var schemes = document.RootElement.GetProperty("components").GetProperty("securitySchemes");
        schemes.TryGetProperty(OpenApiSecurityConstants.OAuth2SchemeName, out var oauth2).ShouldBeTrue();
        var flow = oauth2.GetProperty("flows").GetProperty("authorizationCode");
        flow.GetProperty("authorizationUrl").GetString().ShouldBe(AuthorizeUrl);
        flow.GetProperty("tokenUrl").GetString().ShouldBe(TokenUrl);
        schemes.TryGetProperty(OpenApiSecurityConstants.BearerSchemeName, out _).ShouldBeTrue();
    }

    private static void AssertBearerOnly(string html, JsonDocument document)
    {
        html.ShouldNotContain(DocsClientId);
        html.ShouldContain(OpenApiSecurityConstants.BearerSchemeName);
        html.ShouldNotContain(OpenApiSecurityConstants.OAuth2SchemeName);
        AssertBearerOnlyDocument(document);
    }

    private static void AssertBearerOnlyDocument(JsonDocument document)
    {
        var schemes = document.RootElement.GetProperty("components").GetProperty("securitySchemes");
        schemes.TryGetProperty(OpenApiSecurityConstants.BearerSchemeName, out _).ShouldBeTrue();
        schemes.TryGetProperty(OpenApiSecurityConstants.OAuth2SchemeName, out _).ShouldBeFalse();
    }
}