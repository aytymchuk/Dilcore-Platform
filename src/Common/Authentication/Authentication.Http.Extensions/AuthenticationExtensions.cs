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
        var providers = AuthenticationProviderReader.Read(configuration);
        RegisterSchemes(services, providers);
        ConfigureAuthorization(services);
        RegisterUserContext(services);
        services.AddTelemetryAttributeProvider<UserAttributeProvider>();
        return services;
    }

    private static void RegisterSchemes(
        IServiceCollection services,
        IReadOnlyList<IAuthenticationProvider> providers)
    {
        var events = JwtBearerAuthenticationEvents.Create();
        var builder = services.AddAuthentication(ConfigureDefaults);
        AddProviderSchemes(builder, providers, events);
        AddSelectorScheme(builder, providers);
    }

    private static void ConfigureDefaults(AuthenticationOptions options)
    {
        options.DefaultScheme = AuthenticationSchemeConstants.Selector;
        options.DefaultAuthenticateScheme = AuthenticationSchemeConstants.Selector;
        options.DefaultChallengeScheme = AuthenticationSchemeConstants.Selector;
    }

    private static void AddProviderSchemes(
        AuthenticationBuilder builder,
        IReadOnlyList<IAuthenticationProvider> providers,
        Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents events)
    {
        foreach (var provider in providers)
        {
            provider.AddScheme(builder, events);
        }
    }

    private static void AddSelectorScheme(
        AuthenticationBuilder builder,
        IReadOnlyList<IAuthenticationProvider> providers)
    {
        var selector = new TokenIssuerSchemeSelector(providers);
        var configurator = new SelectorSchemeConfigurator(selector);
        builder.AddPolicyScheme(
            AuthenticationSchemeConstants.Selector,
            AuthenticationSchemeConstants.Selector,
            configurator.Configure);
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