using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Proxy;
using Dilcore.WebApp.Bff.Settings;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class ProxyExtensions
{
    public static IServiceCollection AddApiProxy(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpForwarder();
        services.AddSingleton(new ForwarderRequestConfig { ActivityTimeout = ProxyConstants.ActivityTimeout });
        services.AddSingleton<ApiWarmUp>();

        return services.AddBackendApi(PlatformApi(configuration));
    }

    // The factory pools and renews the connections, so that a new address of an API is picked up.
    public static IServiceCollection AddBackendApi(this IServiceCollection services, BackendApi api)
    {
        services.AddSingleton(api);

        var client = services.AddHttpClient(api.ClientName);
        client.ConfigurePrimaryHttpMessageHandler(CreateHandler);
        // The forwarder logs each proxied request itself.
        client.RemoveAllLoggers();
        client.AddTransientFailureRetry();

        return services;
    }

    public static void MapApiProxy(this IEndpointRouteBuilder endpoints)
    {
        foreach (var api in endpoints.ServiceProvider.GetServices<BackendApi>())
        {
            MapRoutes(endpoints, api);
        }
    }

    private static void MapRoutes(IEndpointRouteBuilder endpoints, BackendApi api)
    {
        var proxy = ActivatorUtilities.CreateInstance<ApiProxy>(endpoints.ServiceProvider, api);
        foreach (var route in api.Routes)
        {
            endpoints.Map(route, proxy.HandleAsync);
        }
    }

    private static BackendApi PlatformApi(IConfiguration configuration)
    {
        var section = configuration.GetSection(PlatformApiSettings.SectionName);
        var settings = section.Get<PlatformApiSettings>() ?? new PlatformApiSettings();

        return new BackendApi(
            ProxyConstants.PlatformApiClientName,
            settings.BaseUrl,
            ProxyConstants.ApiPrefix,
            ProxyConstants.PlatformApiRoutes);
    }

    // Handlers are shared by all users, so they must not keep cookies.
    private static SocketsHttpHandler CreateHandler()
    {
        return new SocketsHttpHandler
        {
            UseProxy = false,
            UseCookies = false,
            AllowAutoRedirect = false,
            ConnectTimeout = ProxyConstants.ConnectTimeout
        };
    }
}