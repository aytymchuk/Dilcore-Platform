using Dilcore.MultiTenant.Http.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.TestingHost;

namespace Dilcore.MultiTenant.Orleans.Extensions.Tests;

public class TenantContextConfigurator : ISiloConfigurator
{
    public void Configure(ISiloBuilder siloBuilder)
    {
        // Add Orleans tenant context integration
        siloBuilder.AddOrleansTenantContext();

        // Register tenant context resolver
        siloBuilder.ConfigureServices(RegisterTenantContextResolver);
    }

    private static void RegisterTenantContextResolver(IServiceCollection services)
    {
        services.AddSingleton<ITenantContextResolver, TenantContextResolver>();
    }
}
