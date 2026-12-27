using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddBffAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = ClerkClientSettingsReader.Read(configuration);
        services.AddSingleton(settings);

        var authentication = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme);
        authentication.AddCookie(SessionCookieSetup.Configure);

        if (settings.HasClient)
        {
            AddClerkSignIn(authentication, settings);
        }

        return services;
    }

    private static void AddClerkSignIn(AuthenticationBuilder authentication, ClerkClientSettings settings)
    {
        AddSessionStore(authentication.Services);
        authentication.AddOpenIdConnect(Configure);

        void Configure(OpenIdConnectOptions options) => ClerkOpenIdConnectSetup.Configure(options, settings);
    }

    private static void AddSessionStore(IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddDistributedMemoryCache();
        services.AddSingleton<SessionLocks>();
        services.AddSingleton<EncryptedTicketStore>();
        services.AddSingleton<ClerkTokenClient>();
        services.AddSingleton<SessionTokenRefresher>();

        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<EncryptedTicketStore>(SessionCookieSetup.UseStore);
    }
}