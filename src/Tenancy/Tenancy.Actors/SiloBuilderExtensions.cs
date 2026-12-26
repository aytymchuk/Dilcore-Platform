using Dilcore.Tenancy.Actors.Profiles;
using Dilcore.Tenancy.Actors.Storage;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Tenancy.Actors;

public static class SiloBuilderExtensions
{
    public static ISiloBuilder AddTenancyActors(this ISiloBuilder builder)
    {
        builder.ConfigureServices(RegisterTenancyActors);

        return builder;
    }

    private static void RegisterTenancyActors(IServiceCollection services)
    {
        services.AddAutoMapper(AddTenantStateMaps);
        services.AddKeyedSingleton<IGrainStorage>("TenantStore", CreateTenantGrainStorage);
    }

    private static void AddTenantStateMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(TenantStateMappingProfile).Assembly);

    private static TenantGrainStorage CreateTenantGrainStorage(IServiceProvider serviceProvider, object? key) =>
        ActivatorUtilities.CreateInstance<TenantGrainStorage>(serviceProvider);
}
