using AutoMapper;
using Dilcore.MediatR.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Data.Core;

/// <summary>
/// Service collection extensions for Data.Core dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Data application services including MediatR handlers and AutoMapper profiles.
    /// </summary>
    public static IServiceCollection AddDataApplication(this IServiceCollection services)
    {
        services.AddMediatRInfrastructure(typeof(ServiceCollectionExtensions).Assembly);
        services.AddAutoMapper(AddDataMaps);

        return services;
    }

    private static void AddDataMaps(IMapperConfigurationExpression cfg)
    {
        cfg.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
    }
}