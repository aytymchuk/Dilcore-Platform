using Auth0.AspNetCore.Authentication.Api;
using Dilcore.Authentication.Auth0;
using Dilcore.Telemetry.Abstractions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Authentication.Http.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddAuth0Authentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authSettings = GetAuth0Settings(configuration);
        services.AddAuth0ApiAuthentication(Configure);

        void Configure(Auth0ApiOptions options) => ConfigureAuth0Api(options, authSettings);
        ConfigureAuthorization(services);
        RegisterUserContext(services);
        services.AddTelemetryAttributeProvider<UserAttributeProvider>();

        return services;
    }

    private static Auth0Settings GetAuth0Settings(IConfiguration configuration)
    {
        return configuration.GetSection("AuthenticationSettings:Auth0").Get<Auth0Settings>()
            ?? throw new InvalidOperationException(
                "Auth0 configuration is required. Please ensure AuthenticationSettings:Auth0 is configured in appsettings.json.");
    }

    private static void ConfigureAuthorization(IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build());
    }

    private static void RegisterUserContext(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<IUserContextProvider, HttpUserContextProvider>();
        services.AddSingleton<IUserContextResolver, UserContextResolver>();
        services.AddScoped<IUserContext>(ResolveUserContext);
    }

    private static void ConfigureAuth0Api(Auth0ApiOptions options, Auth0Settings authSettings)
    {
        options.Domain = authSettings.Domain;
        options.JwtBearerOptions = new JwtBearerOptions
        {
            Audience = authSettings.Audience,
            Events = ConfigureJwtBearerEvents()
        };
    }

    private static IUserContext ResolveUserContext(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IUserContextResolver>().Resolve();

    private static JwtBearerEvents ConfigureJwtBearerEvents()
    {
        return new JwtBearerEvents
        {
            OnAuthenticationFailed = OnAuthenticationFailedAsync,
            OnChallenge = OnChallengeAsync
        };
    }

    private static Task OnAuthenticationFailedAsync(AuthenticationFailedContext context)
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<JwtBearerEvents>>();
        logger.LogAuthenticationFailed(context.Exception, context.Request.Path, context.Exception.Message);
        return Task.CompletedTask;
    }

    private static Task OnChallengeAsync(JwtBearerChallengeContext context)
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<JwtBearerEvents>>();
        if (context.AuthenticateFailure != null)
        {
            logger.LogAuthenticationChallenge(
                context.Request.Path,
                context.Error ?? context.AuthenticateFailure.Message,
                context.ErrorDescription ?? "No description");
        }

        return Task.CompletedTask;
    }
}
