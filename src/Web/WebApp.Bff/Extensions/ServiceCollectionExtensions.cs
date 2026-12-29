using Dilcore.MediatR.Extensions;
using Dilcore.Telemetry.Extensions.OpenTelemetry;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBffServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        services.AddTelemetry(configuration, environment);
        services.AddHealthChecks();
        services.Configure<KestrelServerOptions>(HideServerName);
        services.AddHttpForwarder();
        services.AddPlatformApi(configuration);
        services.AddBffAuthentication(configuration);
        services.AddMediatRInfrastructure(typeof(ServiceCollectionExtensions).Assembly);
        services.AddScoped<EntityResponses>();

        return services;
    }

    private static void HideServerName(KestrelServerOptions options) => options.AddServerHeader = false;
}