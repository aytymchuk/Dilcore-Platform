using Dilcore.Telemetry.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Authentication.Http.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddPlatformAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = ClerkSettingsReader.Read(configuration);
        RegisterScheme(services, settings);
        ConfigureAuthorization(services);
        RegisterUserContext(services);
        services.AddTelemetryAttributeProvider<UserAttributeProvider>();
        return services;
    }

    private static void RegisterScheme(IServiceCollection services, ClerkSettings settings)
    {
        var events = JwtBearerAuthenticationEvents.Create();
        var scheme = new ClerkAuthenticationScheme(settings, events);
        services.AddAuthentication(AuthenticationSchemeConstants.Clerk)
            .AddJwtBearer(AuthenticationSchemeConstants.Clerk, scheme.Configure);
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

    private static IUserContext ResolveUserContext(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IUserContextResolver>().Resolve();
}