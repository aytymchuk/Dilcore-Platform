using Dilcore.Data.Actors.Abstractions;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Hosting;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

public static class SiloBuilderExtensions
{
    public static ISiloBuilder AddDataActors(this ISiloBuilder builder)
    {
        builder.ConfigureServices(RegisterDataActors);

        return builder;
    }

    private static void RegisterDataActors(IServiceCollection services)
    {
        services.AddRecordSerialization();
        services.AddAutoMapper(AddDataActorMaps);
        services.AddKeyedSingleton<IGrainStorage>(DataGrainStores.Records, CreateRecordStorage);
    }

    private static RecordGrainStorage CreateRecordStorage(IServiceProvider serviceProvider, object? key) =>
        ActivatorUtilities.CreateInstance<RecordGrainStorage>(serviceProvider);

    private static void AddDataActorMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(SiloBuilderExtensions).Assembly);
}