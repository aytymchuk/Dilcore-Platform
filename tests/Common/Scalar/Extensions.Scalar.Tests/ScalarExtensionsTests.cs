using Dilcore.Extensions.OpenApi.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Extensions.Scalar.Tests;

[TestFixture]
public class ScalarExtensionsTests
{
    [Test]
    public async Task UseScalarDocumentation_WithDefaultSettings_ShouldReturnApp()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddOpenApi();
        await using var app = builder.Build();

        // Act
        var result = app.UseScalarDocumentation();

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(app);
    }

    [Test]
    public async Task UseScalarDocumentation_WithCustomSettings_ShouldReturnApp()
    {
        // Act
        await using var app = await CreateAppAsync();
        var result = app.UseScalarDocumentation(ApplyCustomSettings);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(app);
    }

    private static void ApplyCustomSettings(ScalarSettings settings)
    {
        settings.Title = "My Custom API";
        settings.Version = "v2.0";
        settings.Endpoint = "/custom-api-doc";
        settings.Theme = ScalarTheme.Mars;
    }

    [Test]
    public async Task UseScalarDocumentation_WithAuthentication_ShouldReturnApp()
    {
        // Act
        await using var app = await CreateAppAsync();
        var result = app.UseScalarDocumentation(ApplyAuthenticationSettings);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(app);
    }

    private static void ApplyAuthenticationSettings(ScalarSettings settings)
    {
        settings.Authentication = new ScalarAuthenticationSettings
        {
            ClientId = "test-client-id",
            ClientSecret = "test-client-secret",
            Audience = "https://api.example.com",
            PreferredSecurityScheme = OpenApiSecurityConstants.Auth0SchemeName,
            Scopes = ["openid", "profile", "email"]
        };
    }

    [Test]
    public async Task UseScalarDocumentation_WithNullAuthentication_ShouldReturnApp()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddOpenApi();
        await using var app = builder.Build();

        // Act
        var result = app.UseScalarDocumentation(ClearAuthentication);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBe(app);
    }

    [Test]
    public async Task UseScalarDocumentation_WithConfigureAction_ShouldApplySettings()
    {
        // Act
        await using var app = await CreateAppAsync();
        var configureInvoked = false;
        ScalarSettings? capturedSettings = null;
        app.UseScalarDocumentation(CaptureAndApplySettings);

        // Assert
        AssertConfiguredSettings(configureInvoked, capturedSettings);

        void CaptureAndApplySettings(ScalarSettings settings)
        {
            configureInvoked = true;
            capturedSettings = settings;
            ApplyModifiedSettings(settings);
        }
    }

    private static void ClearAuthentication(ScalarSettings settings)
    {
        settings.Authentication = null;
    }

    private static async Task<WebApplication> CreateAppAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddOpenApi();
        return builder.Build();
    }

    private static void ApplyModifiedSettings(ScalarSettings settings)
    {
        settings.Title = "Modified Title";
        settings.Version = "v2";
        settings.Theme = ScalarTheme.BluePlanet;
    }

    private static void AssertConfiguredSettings(bool configureInvoked, ScalarSettings? capturedSettings)
    {
        configureInvoked.ShouldBeTrue();
        capturedSettings.ShouldNotBeNull();
        capturedSettings.Title.ShouldBe("Modified Title");
        capturedSettings.Version.ShouldBe("v2");
        capturedSettings.Theme.ShouldBe(ScalarTheme.BluePlanet);
        capturedSettings.Endpoint.ShouldBe(ScalarConstants.Endpoint);
    }
}