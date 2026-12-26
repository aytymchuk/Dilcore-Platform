using Dilcore.Extensions.OpenApi.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Microsoft.AspNetCore.Builder;

namespace Dilcore.Extensions.Scalar;

public static class ScalarExtensions
{
    /// <summary>
    /// Configures Scalar documentation.
    /// <para>
    /// Note: If <see cref="ScalarSettings.Authentication"/> is null, OAuth2 configuration will be skipped.
    /// </see>
    /// </para>
    /// </summary>
    public static WebApplication UseScalarDocumentation(this WebApplication app, Action<ScalarSettings>? configure = null)
    {
        var settings = new ScalarSettings();

        configure?.Invoke(settings);
        MapScalarDocumentation(app, settings);

        return app;
    }

    private static void MapScalarDocumentation(WebApplication app, ScalarSettings settings)
    {
        app.MapScalarApiReference(settings.Endpoint, Configure)
            .AllowAnonymous()
            .ExcludeFromMultiTenantResolution();

        void Configure(ScalarOptions options) => ConfigureScalarOptions(options, settings);
    }

    private static void ConfigureScalarOptions(ScalarOptions options, ScalarSettings settings)
    {
        options.Title = $"{settings.Title} {settings.Version}";
        options.Theme = settings.Theme;

        options
            // Prefer auth0 (OAuth2) by default
            .AddPreferredSecuritySchemes(settings.Authentication?.PreferredSecurityScheme ?? OpenApiSecurityConstants.Auth0SchemeName)
            // Configure OAuth2 authorization code flow for Auth0
            .AddAuthorizationCodeFlow(OpenApiSecurityConstants.Auth0SchemeName, ConfigureFlow)
            // Configure Bearer token authentication for manual token input
            .AddHttpAuthentication(OpenApiSecurityConstants.BearerSchemeName, ConfigureBearer);

        void ConfigureFlow(AuthorizationCodeFlow flow) => ConfigureAuthorizationCodeFlow(flow, settings);

        static void ConfigureBearer(ScalarHttpSecurityScheme auth)
        {
            auth.Token = string.Empty;
        }
    }

    private static void ConfigureAuthorizationCodeFlow(AuthorizationCodeFlow flow, ScalarSettings settings)
    {
        if (settings.Authentication is null)
        {
            return;
        }

        flow.ClientId = settings.Authentication.ClientId;
        flow.ClientSecret = settings.Authentication.ClientSecret;
        // For Auth0, 'openid' is required for ID tokens
        flow.SelectedScopes = settings.Authentication.Scopes;
        AddAudienceQueryParameter(flow, settings.Authentication.Audience);
    }

    private static void AddAudienceQueryParameter(AuthorizationCodeFlow flow, string? audience)
    {
        // Auth0 requires the audience parameter for token requests
        if (string.IsNullOrEmpty(audience))
        {
            return;
        }

        flow.AddQueryParameter(OpenApiSecurityConstants.AudienceParameter, audience);
    }
}
