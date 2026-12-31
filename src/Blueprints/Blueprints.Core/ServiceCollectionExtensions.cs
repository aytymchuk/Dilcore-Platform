using AutoMapper;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;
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
        services.AddScoped<InheritanceReader>();
        services.AddScoped<TakenFieldNamesReader>();
        services.AddScoped<ReferenceChainReader>();
        services.AddSingleton(ModelLockWait.Default);
        services.AddEntityDependencySources();

        return services;
    }

    // The order of the sources is the order of the list a refused deletion returns.
    private static void AddEntityDependencySources(this IServiceCollection services)
    {
        services.AddScoped<IEntityDependencySource, BasedOnDependencySource>();
        services.AddScoped<IEntityDependencySource, RelationshipDependencySource>();
        services.AddScoped<IEntityDependencySource, RecordsDependencySource>();
    }

    private static void AddBlueprintsMaps(IMapperConfigurationExpression cfg)
    {
        cfg.AddMaps(typeof(ServiceCollectionExtensions).Assembly);
    }

    private static void RegisterEntityDefinitionBehaviors(this MediatRServiceConfiguration cfg)
    {
        // First, so that the lock is held around every check below.
        cfg.RegisterModelLockBehaviors();
        cfg.AddBehavior<ValidateFieldSchemaNamesBehavior<CreateEntityDefinitionCommand>>();
        cfg.AddBehavior<ValidateFieldSchemaNamesBehavior<UpdateEntityDefinitionCommand>>();
        cfg.AddBehavior<UniqueSchemaNameBehavior>();
        cfg.AddBehavior<ValidateExtendsEntityBehavior>();
        cfg.AddBehavior<ValidateCreateEntityReferencesBehavior>();
        cfg.AddBehavior<ValidateReferencedEntityBehavior>();
        cfg.AddBehavior<BlockedDeletionBehavior>();
        cfg.RegisterDescriptionBehaviors();
        cfg.RegisterInheritanceBehaviors();
    }

    private static void RegisterModelLockBehaviors(this MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<SerializeModelChangesBehavior<CreateEntityDefinitionCommand, Result<EntityDefinition>>>();
        cfg.AddBehavior<SerializeModelChangesBehavior<UpdateEntityDefinitionCommand, Result<EntityDefinition>>>();
        cfg.AddBehavior<SerializeModelChangesBehavior<AddEntityReferenceCommand, Result<EntityDefinition>>>();
        cfg.AddBehavior<SerializeModelChangesBehavior<UpdateEntityReferenceCommand, Result<EntityDefinition>>>();
        cfg.AddBehavior<SerializeModelChangesBehavior<RemoveEntityReferenceCommand, Result>>();
        cfg.AddBehavior<SerializeModelChangesBehavior<DeleteEntityDefinitionCommand, Result>>();
    }

    private static void RegisterDescriptionBehaviors(this MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<DescribeRelationshipsBehavior<GetEntityDefinitionQuery>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<CreateEntityDefinitionCommand>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<UpdateEntityDefinitionCommand>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<AddEntityReferenceCommand>>();
        cfg.AddBehavior<DescribeRelationshipsBehavior<UpdateEntityReferenceCommand>>();
        cfg.AddBehavior<DescribePagedRelationshipsBehavior>();
        cfg.AddBehavior<DescribePagedDerivedBehavior>();
    }

    // Not for a created definition. The list only names the derived entities, in DescribePagedDerivedBehavior.
    private static void RegisterInheritanceBehaviors(this MediatRServiceConfiguration cfg)
    {
        cfg.AddBehavior<DescribeInheritanceBehavior<GetEntityDefinitionQuery>>();
        cfg.AddBehavior<DescribeInheritanceBehavior<UpdateEntityDefinitionCommand>>();
        cfg.AddBehavior<DescribeInheritanceBehavior<AddEntityReferenceCommand>>();
        cfg.AddBehavior<DescribeInheritanceBehavior<UpdateEntityReferenceCommand>>();
    }
}