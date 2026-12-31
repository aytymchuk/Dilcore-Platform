using AutoMapper;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Data.Store;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataStore(this IServiceCollection services)
    {
        services.AddAutoMapper(AddDataStoreMaps);

        return services;
    }

    private static void AddDataStoreMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
}