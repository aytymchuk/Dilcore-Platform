using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class EntityDefinitionGrainSetup
{
    public static readonly Guid TenantId = Guid.Parse("11111111-1111-7111-8111-111111111111");

    public static IEntityDefinitionGrain GetGrain(TestCluster cluster, Guid? id = null) =>
        GetGrain(cluster, id ?? Guid.CreateVersion7(), TenantId);

    public static IEntityDefinitionGrain GetGrain(TestCluster cluster, Guid id, Guid tenantId) =>
        cluster.GrainFactory.GetGrain<IEntityDefinitionGrain>(id, tenantId.ToString("D"));

    public static IEntityRelationshipGrain GetGate(TestCluster cluster, Guid? tenantId = null) =>
        cluster.GrainFactory.GetGrain<IEntityRelationshipGrain>((tenantId ?? TenantId).ToString("D"));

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
        TestCluster cluster,
        Guid sourceId,
        Guid targetId,
        string schemaName,
        string referenceType,
        string relatedSchemaName)
    {
        return GetGate(cluster).AddAsync(sourceId, new AddEntityReferenceGrainCommand
        {
            SchemaName = schemaName,
            ReferenceType = referenceType,
            RelatedEntityDefinitionId = targetId,
            RelatedEntitySchemaName = relatedSchemaName
        });
    }
}