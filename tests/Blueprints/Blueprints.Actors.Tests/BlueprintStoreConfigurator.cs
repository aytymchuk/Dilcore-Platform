using Microsoft.Extensions.DependencyInjection;
using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

public class BlueprintStoreConfigurator : ISiloConfigurator
{
    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddMemoryGrainStorage(SiloBuilderExtensions.StoreName);
        siloBuilder.AddMemoryGrainStorage(SiloBuilderExtensions.RelationshipStoreName);
        siloBuilder.UseInMemoryReminderService();
        siloBuilder.ConfigureServices(RegisterTimeProvider);
    }

    private static void RegisterTimeProvider(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
    }
}