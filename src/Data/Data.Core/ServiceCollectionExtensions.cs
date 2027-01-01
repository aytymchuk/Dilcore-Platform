using AutoMapper;
using Dilcore.Data.Core.Features.Records.Create;
using Dilcore.Data.Core.Features.Records.Create.Behaviors;
using Dilcore.Data.Core.Features.Records.Delete;
using Dilcore.Data.Core.Features.Records.Get;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Features.Records.Update;
using Dilcore.MediatR.Extensions;
using FluentResults;
using MediatR;
using Newtonsoft.Json.Linq;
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
        services.AddScoped<EntitySchemaContext>();
        services.AddScoped<CreateRecordContext>();
        services.AddScoped<UpdateRecordContext>();

        return services;
    }

    private static void AddDataMaps(IMapperConfigurationExpression cfg)
    {
        cfg.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
    }

    private static void RegisterRecordBehaviors(MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>,
            LoadEntitySchemaBehavior<CreateRecordCommand, CreatedRecord>>();
        cfg.AddBehavior<IPipelineBehavior<GetRecordQuery, Result<JObject>>,
            LoadEntitySchemaBehavior<GetRecordQuery, JObject>>();
        cfg.AddBehavior<IPipelineBehavior<UpdateRecordCommand, Result<JObject>>,
            LoadEntitySchemaBehavior<UpdateRecordCommand, JObject>>();
        cfg.AddBehavior<IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>,
            RefuseAbstractEntityBehavior<CreateRecordCommand, CreatedRecord>>();
        cfg.AddBehavior<ValidateRecordFieldsBehavior>();
        cfg.AddBehavior<IPipelineBehavior<UpdateRecordCommand, Result<JObject>>,
            RefuseAbstractEntityBehavior<UpdateRecordCommand, JObject>>();
        cfg.AddBehavior<ValidateRecordChangesBehavior>();
        cfg.AddBehavior<IPipelineBehavior<DeleteRecordCommand, Result<Guid>>,
            LoadEntitySchemaBehavior<DeleteRecordCommand, Guid>>();
        cfg.AddBehavior<IPipelineBehavior<DeleteRecordCommand, Result<Guid>>,
            RefuseAbstractEntityBehavior<DeleteRecordCommand, Guid>>();
    }
}