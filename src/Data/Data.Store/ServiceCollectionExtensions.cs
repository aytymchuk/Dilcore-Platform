using AutoMapper;
using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Store.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Data.Store;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataStore(this IServiceCollection services)
    {
        services.AddAutoMapper(AddDataStoreMaps);
        services.AddScoped<IRecordRepository, RecordRepository>();
        services.AddScoped<IRecordLinkRepository, RecordLinkRepository>();
        services.AddSingleton<LinkIndexRegistry>();

        return services;
    }

    private static void AddDataStoreMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
}