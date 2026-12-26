using Dilcore.Configuration.Extensions;
using Dilcore.CorrelationId.Http.Extensions;
using Dilcore.Extensions.OpenApi;
using Dilcore.Extensions.OpenApi.Abstractions;
using Dilcore.Extensions.Scalar;
using Dilcore.MultiTenant.Http.Extensions;
using Dilcore.WebApi.Middleware;
using Dilcore.WebApi.Settings;
using Finbuckle.MultiTenant.AspNetCore.Extensions;

namespace Dilcore.WebApi.Extensions;

public static class MiddlewarePipelineExtensions
{
    public static WebApplication UseApplicationMiddleware(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        UseDevelopmentDocumentation(app);
        app.UseHttpsRedirection();
        app.UseCorrelationId();
        app.UseMultiTenant();
        app.UseAuthentication();
        app.UseMultiTenantEnforcement();
        app.UseMiddleware<UserTenantAuthorizeMiddleware>();
        app.UseAuthorization();

        return app;
    }

    private static void UseDevelopmentDocumentation(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseApiDocumentation();
        }
    }

    private static void UseApiDocumentation(this WebApplication app)
    {
        app.UseOpenApiDocumentation(ExcludeOpenApiFromMultiTenantResolution);
        app.UseScalarDocumentation(ConfigureScalarDocumentation);

        void ConfigureScalarDocumentation(ScalarSettings scalar) => ConfigureScalar(app, scalar);
    }

    private static void ExcludeOpenApiFromMultiTenantResolution(IEndpointConventionBuilder configure)
    {
        configure.ExcludeFromMultiTenantResolution();
    }

    private static void ConfigureScalar(WebApplication app, ScalarSettings scalar)
    {
        ApplyOpenApiSettings(app, scalar);
        ApplyScalarAuthentication(app, scalar);
    }

    private static void ApplyOpenApiSettings(WebApplication app, ScalarSettings scalar)
    {
        var openApiSettings = app.Services.GetService<OpenApiSettings>();
        if (openApiSettings == null)
        {
            return;
        }

        scalar.Title = openApiSettings.Name;
        scalar.Version = openApiSettings.Version;
    }

    private static void ApplyScalarAuthentication(WebApplication app, ScalarSettings scalar)
    {
        var authSettings = app.Configuration.GetRequiredSettings<AuthenticationSettings>();
        if (authSettings.Auth0 == null)
        {
            return;
        }

        scalar.Authentication = CreateScalarAuthentication(authSettings);
    }

    private static ScalarAuthenticationSettings CreateScalarAuthentication(AuthenticationSettings authSettings)
    {
        return new ScalarAuthenticationSettings
        {
            ClientId = authSettings.Auth0!.ClientId,
            ClientSecret = authSettings.Auth0.ClientSecret,
            Audience = authSettings.Auth0.Audience,
            Scopes = new HashSet<string>(authSettings.Scopes ?? ["openid", "profile", "email"])
        };
    }
}
