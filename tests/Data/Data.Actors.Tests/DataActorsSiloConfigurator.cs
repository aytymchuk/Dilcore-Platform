using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Orleans.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Hosting;
using Orleans.TestingHost;

namespace Dilcore.Data.Actors.Tests;

public class DataActorsSiloConfigurator : ISiloConfigurator
{
    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddOrleansTenantContext();
        siloBuilder.AddDataActors();
        siloBuilder.ConfigureServices(RegisterTestServices);
    }

    private static void RegisterTestServices(IServiceCollection services)
    {
        services.AddSingleton<TimeProvider, DelegatingTimeProvider>();
        services.AddSingleton<ITenantContextResolver, TestTenantContextResolver>();
        services.AddScoped(ResolveRepository);
    }

    private static Dilcore.Data.Core.Abstractions.IRecordRepository ResolveRepository(IServiceProvider _) =>
        DataActorsTestStore.ResolveRepository();
}