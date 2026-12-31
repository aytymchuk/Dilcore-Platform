using AutoMapper;
using Dilcore.Blueprints.Actors.Profiles;
using Dilcore.Blueprints.Actors.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Orleans.Storage;

namespace Dilcore.Blueprints.Actors;

public static class SiloBuilderExtensions
{
    public const string StoreName = "BlueprintDefinitionStore";
    public const string RelationshipStoreName = "BlueprintRelationshipStore";

    public static ISiloBuilder AddBlueprintsActors(this ISiloBuilder builder)
    {
        builder.ConfigureServices(RegisterBlueprintActors);

        return builder;
    }

    private static void RegisterBlueprintActors(IServiceCollection services)
    {
        services.AddAutoMapper(AddBlueprintStateMaps);
        services.AddKeyedSingleton<IGrainStorage>(StoreName, CreateBlueprintDefinitionStorage);
        services.AddKeyedSingleton<IGrainStorage>(RelationshipStoreName, CreateBlueprintRelationshipStorage);
        services.TryAddSingleton<RelationshipRecoveryOptions>();
    }

    private static void AddBlueprintStateMaps(IMapperConfigurationExpression options) =>
        options.AddMaps(typeof(EntityDefinitionStateMappingProfile).Assembly);

    private static BlueprintDefinitionStorage CreateBlueprintDefinitionStorage(IServiceProvider serviceProvider, object? key) =>
        ActivatorUtilities.CreateInstance<BlueprintDefinitionStorage>(serviceProvider);

    private static BlueprintRelationshipStorage CreateBlueprintRelationshipStorage(IServiceProvider serviceProvider, object? key) =>
        ActivatorUtilities.CreateInstance<BlueprintRelationshipStorage>(serviceProvider);
}