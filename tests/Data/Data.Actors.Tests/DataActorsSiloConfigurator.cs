using Dilcore.Data.Core.Abstractions;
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
        services.AddSingleton<ITenantContextResolver, RequestContextTenantResolver>();
        services.AddScoped(ResolveRepository);
        services.AddScoped(ResolveLinks);
    }

    private static IRecordRepository ResolveRepository(IServiceProvider _) =>
        DataActorsTestStore.ResolveRepository();

    private static IRecordLinkRepository ResolveLinks(IServiceProvider _) => DataActorsTestStore.Links.Object;
}