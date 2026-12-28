using Dilcore.MediatR.Extensions;
using Dilcore.Telemetry.Extensions.OpenTelemetry;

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
        services.AddPlatformApiProxy(configuration);
        services.AddBffAuthentication(configuration);
        services.AddMediatRInfrastructure(typeof(ServiceCollectionExtensions).Assembly);

        return services;
    }
}