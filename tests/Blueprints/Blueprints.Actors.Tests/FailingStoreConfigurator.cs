using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;
using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

public class FailingStoreConfigurator : ISiloConfigurator
{
    private const string InnerStore = "inner";

    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddMemoryGrainStorage(InnerStore);
        siloBuilder.ConfigureServices(RegisterServices);
    }

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddKeyedSingleton<IGrainStorage>(SiloBuilderExtensions.StoreName, CreateStorage);
    }

    private static FailingGrainStorage CreateStorage(IServiceProvider services, object? name) =>
        new(services.GetRequiredKeyedService<IGrainStorage>(InnerStore));
}