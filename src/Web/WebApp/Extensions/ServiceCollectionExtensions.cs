using System.Security.Claims;
using Auth0.AspNetCore.Authentication;
using Dilcore.Configuration.Extensions;
using Dilcore.Telemetry.Extensions.OpenTelemetry;
using Dilcore.WebApi.Client;
using Dilcore.WebApp.Behaviors;
using Dilcore.WebApp.Constants;
using Dilcore.WebApp.Http;
using Dilcore.WebApp.Settings;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using MudBlazor.Services;

namespace Dilcore.WebApp.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebAppServices(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        AddUiServices(services);

        services.AddMudServices();
        services.AddMediatRInfrastructure();
        services.AddPlatformApiServices(configuration);

        services.AddObservability(configuration, environment);
        services.AddAuthenticationServices(configuration);
        services.AddForwardedHeaders();

        return services;
    }

    private static void AddUiServices(IServiceCollection services)
    {
        services.AddRazorComponents()
            .AddInteractiveServerComponents();

        services.AddHttpContextAccessor();

        services.AddScoped<Services.IAppNavigator, Services.AppNavigator>();
        services.AddScoped<Services.IBlazorTenantAccessor, Services.BlazorTenantAccessor>();
        services.AddScoped<Services.Loading.ILoadingService, Services.Loading.LoadingService>();
    }

    public static IServiceCollection AddMediatRInfrastructure(this IServiceCollection services)
    {
        services.AddMediatR(RegisterWebAppServices);

        // Register the redirect behavior for 401 Unauthorized responses
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RedirectOnUnauthorizedBehavior<,>));

        // Register the snackbar result behavior for all ResultBase responses
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(SnackbarResultBehavior<,>));

        return services;
    }

    public static IServiceCollection AddPlatformApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetRequiredSettings<ApiSettings>();

        services.AddTransient<AccessTokenDelegatingHandler>();

        services.AddPlatformApiClients(ConfigureApiOptions, AddAccessTokenHandler);

        void ConfigureApiOptions(ApiSettings options)
        {
            options.BaseUrl = settings.BaseUrl;
            options.Timeout = settings.Timeout;
            options.RetryCount = settings.RetryCount;
            options.RetryDelaySeconds = settings.RetryDelaySeconds;
        }

        return services;
    }

    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        services.AddTelemetry(configuration, environment);
        return services;
    }

    public static IServiceCollection AddForwardedHeaders(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(ConfigureForwardedHeaders);
        return services;
    }

    public static IServiceCollection AddAuthenticationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var auth0Settings = GetAuth0Settings(configuration);

        if (auth0Settings is null)
        {
            return services;
        }

        ConfigureAuth0Authentication(services, auth0Settings);
        return services;
    }

    private static Auth0Settings? GetAuth0Settings(IConfiguration configuration)
    {
        var authSettings = configuration.GetRequiredSettings<AuthenticationSettings>();
        return authSettings?.Auth0;
    }

    private static void ConfigureAuth0Authentication(IServiceCollection services, Auth0Settings auth0Settings)
    {
        services.AddAuth0WebAppAuthentication(ConfigureWebApp)
            .WithAccessToken(ConfigureAccessToken);

        void ConfigureWebApp(Auth0WebAppOptions options) => ApplyAuth0WebAppOptions(options, auth0Settings);

        void ConfigureAccessToken(Auth0WebAppWithAccessTokenOptions options) =>
            ApplyAccessTokenOptions(options, auth0Settings);
    }

    private static void ApplyAuth0WebAppOptions(Auth0WebAppOptions options, Auth0Settings auth0Settings)
    {
        options.Domain = auth0Settings.Domain;
        options.ClientId = auth0Settings.ClientId;
        options.ClientSecret = auth0Settings.ClientSecret;
        options.Scope = auth0Settings.Scope;
        options.OpenIdConnectEvents = CreateOpenIdConnectEvents();
    }

    private static OpenIdConnectEvents CreateOpenIdConnectEvents()
    {
        return new OpenIdConnectEvents
        {
            OnTokenValidated = AddAccessTokenClaimAsync
        };
    }

    private static Task AddAccessTokenClaimAsync(TokenValidatedContext context)
    {
        TryAddAccessTokenClaim(context);
        return Task.CompletedTask;
    }

    private static void TryAddAccessTokenClaim(TokenValidatedContext context)
    {
        if (context.TokenEndpointResponse?.AccessToken is not { } accessToken)
        {
            return;
        }

        var identity = context.Principal?.Identity as ClaimsIdentity;
        identity?.AddClaim(new Claim(AuthConstants.AccessTokenClaim, accessToken));
    }

    private static void ApplyAccessTokenOptions(Auth0WebAppWithAccessTokenOptions options, Auth0Settings auth0Settings)
    {
        options.Audience = auth0Settings.Audience;
        options.Scope = auth0Settings.Scope;

        options.UseRefreshTokens = true;

        options.Events = new Auth0WebAppWithAccessTokenEvents
        {
            OnMissingAccessToken = HandleMissingTokenAsync,
            OnMissingRefreshToken = HandleMissingTokenAsync
        };
    }

    private static void RegisterWebAppServices(MediatRServiceConfiguration cfg)
    {
        cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly);
    }

    private static void AddAccessTokenHandler(IHttpClientBuilder builder)
    {
        builder.AddHttpMessageHandler<AccessTokenDelegatingHandler>();
    }

    private static void ConfigureForwardedHeaders(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    }

    private static async Task HandleMissingTokenAsync(HttpContext context)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var authenticationProperties = new LoginAuthenticationPropertiesBuilder().WithRedirectUri("/").Build();
        await context.ChallengeAsync(Auth0Constants.AuthenticationScheme, authenticationProperties);
    }
}
