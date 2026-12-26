using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class EntityDefinitionGrainSetup
{
    public static IEntityDefinitionGrain GetGrain(TestCluster cluster, Guid? id = null) =>
        cluster.GrainFactory.GetGrain<IEntityDefinitionGrain>(id ?? Guid.CreateVersion7());

    public static async Task<(IEntityDefinitionGrain Source, IEntityDefinitionGrain Target, Guid SourceId, Guid TargetId)>
        CreateNamedPairAsync(TestCluster cluster, string sourceName, string targetName)
    {
        var sourceId = Guid.CreateVersion7();
        var targetId = Guid.CreateVersion7();
        var source = GetGrain(cluster, sourceId);
        var target = GetGrain(cluster, targetId);

        await source.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: sourceName));
        await target.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: targetName));

        return (source, target, sourceId, targetId);
    }

    public static Task<EntityDefinitionGrainResult> AddReferenceAsync(
        IEntityDefinitionGrain source,
        Guid targetId,
        string schemaName,
        string referenceType,
        string relatedSchemaName)
    {
        return source.AddReferenceAsync(new AddEntityReferenceGrainCommand
        {
            SchemaName = schemaName,
            ReferenceType = referenceType,
            RelatedEntityDefinitionId = targetId,
            RelatedEntitySchemaName = relatedSchemaName
        });
    }
}
