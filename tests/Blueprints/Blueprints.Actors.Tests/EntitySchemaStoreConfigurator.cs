using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

public class EntitySchemaStoreConfigurator : ISiloConfigurator
{
    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddOrleansTenantContext();
        siloBuilder.AddBlueprintsActors();
        siloBuilder.ConfigureServices(RegisterServices);
    }

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITenantContextResolver, RequestContextTenantResolver>();
        services.AddScoped(ResolveRepository);
    }

    private static IEntityDefinitionRepository ResolveRepository(IServiceProvider _) =>
        EntitySchemaTestStore.Resolve();
}