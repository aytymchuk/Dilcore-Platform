using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Proxy;
using Dilcore.WebApp.Bff.Settings;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class ProxyExtensions
{
    public static IServiceCollection AddPlatformApiProxy(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(PlatformApiSettings.SectionName);
        services.AddSingleton(section.Get<PlatformApiSettings>() ?? new PlatformApiSettings());

        services.AddHttpForwarder();
        services.AddSingleton(new ForwarderRequestConfig { ActivityTimeout = ProxyConstants.ActivityTimeout });
        services.AddSingleton<PlatformApiProxy>();
        services.AddHttpClient();
        services.AddSingleton<ApiWarmUp>();

        return services;
    }

    public static void MapPlatformApiProxy(this IEndpointRouteBuilder endpoints)
    {
        var proxy = endpoints.ServiceProvider.GetRequiredService<PlatformApiProxy>();
        foreach (var area in ProxyConstants.Areas)
        {
            endpoints.Map(area, proxy.HandleAsync);
        }
    }
}