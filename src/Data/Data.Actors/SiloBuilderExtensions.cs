using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Hosting;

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
        services.AddAutoMapper(AddDataActorMaps);
    }

    private static void AddDataActorMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(SiloBuilderExtensions).Assembly);
}