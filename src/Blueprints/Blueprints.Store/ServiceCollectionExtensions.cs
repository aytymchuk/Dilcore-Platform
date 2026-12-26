using AutoMapper;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Store.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Store;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBlueprintsStore(this IServiceCollection services)
    {
        services.AddAutoMapper(AddBlueprintsStoreMaps);
        services.AddSingleton<BlueprintsIndexInitializer>();
        services.AddScoped<IEntityDefinitionRepository, EntityDefinitionRepository>();

        return services;
    }

    private static void AddBlueprintsStoreMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
}
