using AutoMapper;
using Dilcore.Data.Core.Features.Records.Commands.Create;
using Dilcore.Data.Core.Features.Records.Commands.Create.Behaviors;
using Dilcore.MediatR.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Data.Core;

/// <summary>
/// Service collection extensions for Data.Core dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Data application services including MediatR handlers, pipeline behaviors, and AutoMapper profiles.
    /// </summary>
    public static IServiceCollection AddDataApplication(this IServiceCollection services)
    {
        services.AddMediatRInfrastructure(typeof(ServiceCollectionExtensions).Assembly, RegisterRecordBehaviors);
        services.AddAutoMapper(AddDataMaps);
        services.AddSingleton<RecordGrainAccessor>();
        services.AddScoped<CreateRecordContext>();

        return services;
    }

    private static void AddDataMaps(IMapperConfigurationExpression cfg)
    {
        cfg.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
    }

    private static void RegisterRecordBehaviors(MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<LoadEntitySchemaBehavior>();
        cfg.AddBehavior<ValidateRecordFieldsBehavior>();
    }
}