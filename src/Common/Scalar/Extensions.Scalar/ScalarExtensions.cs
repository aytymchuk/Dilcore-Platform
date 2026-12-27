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
        options.AddHttpAuthentication(OpenApiSecurityConstants.BearerSchemeName, ConfigureBearer);
        AddOAuth2IfConfigured(options, settings);
    }

    private static void AddOAuth2IfConfigured(ScalarOptions options, ScalarSettings settings)
    {
        if (settings.Authentication is null)
        {
            return;
        }

        options.AddPreferredSecuritySchemes(
            settings.Authentication.PreferredSecurityScheme ?? OpenApiSecurityConstants.OAuth2SchemeName);
        options.AddAuthorizationCodeFlow(OpenApiSecurityConstants.OAuth2SchemeName, ConfigureFlow);

        void ConfigureFlow(AuthorizationCodeFlow flow) => ConfigureAuthorizationCodeFlow(flow, settings);
    }

    private static void ConfigureBearer(ScalarHttpSecurityScheme auth)
    {
        auth.Token = string.Empty;
    }

    private static void ConfigureAuthorizationCodeFlow(AuthorizationCodeFlow flow, ScalarSettings settings)
    {
        flow.ClientId = settings.Authentication!.ClientId;
        flow.Pkce = Pkce.Sha256;
        flow.SelectedScopes = settings.Authentication.Scopes;
        AddResourceParameters(flow, settings.Authentication.Audience);
    }

    private static void AddResourceParameters(AuthorizationCodeFlow flow, string? audience)
    {
        if (string.IsNullOrEmpty(audience))
        {
            return;
        }

        flow.AddQueryParameter(OpenApiSecurityConstants.ResourceParameter, audience);
        flow.AddBodyParameter(OpenApiSecurityConstants.ResourceParameter, audience);
    }
}