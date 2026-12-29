using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.MediatR.Extensions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Core;

/// <summary>
/// Service collection extensions for Blueprints.Core dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Blueprints Application services including MediatR handlers and AutoMapper profiles.
    /// </summary>
    public static IServiceCollection AddBlueprintsApplication(this IServiceCollection services)
    {
        services.AddMediatRInfrastructure(typeof(ServiceCollectionExtensions).Assembly, RegisterEntityDefinitionBehaviors);
        services.AddAutoMapper(AddBlueprintsMaps);
        services.AddSingleton<EntityDefinitionGrainAccessor>();
        services.AddScoped<RelationshipDescriber>();

        return services;
    }

    private static void AddBlueprintsMaps(IMapperConfigurationExpression cfg)
    {
        cfg.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
    }

    private static void RegisterEntityDefinitionBehaviors(this MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<ValidateFieldSchemaNamesBehavior<CreateEntityDefinitionCommand>>();
        cfg.AddBehavior<ValidateFieldSchemaNamesBehavior<UpdateEntityDefinitionCommand>>();
        cfg.AddBehavior<UniqueSchemaNameBehavior>();
        cfg.AddBehavior<ValidateExtendsEntityBehavior>();
        cfg.AddBehavior<ValidateCreateEntityReferencesBehavior>();
        cfg.AddBehavior<ValidateReferencedEntityBehavior>();
        cfg.RegisterDescriptionBehaviors();
    }

    private static void RegisterDescriptionBehaviors(this MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<DescribeRelationshipsBehavior<GetEntityDefinitionQuery>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<CreateEntityDefinitionCommand>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<UpdateEntityDefinitionCommand>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<AddEntityReferenceCommand>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<UpdateEntityReferenceCommand>>();
        cfg.AddBehavior<DescribePagedRelationshipsBehavior>();
    }
}