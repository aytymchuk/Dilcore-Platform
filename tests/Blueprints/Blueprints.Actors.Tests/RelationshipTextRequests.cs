using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class RelationshipTextRequests
{
    public static IEntityRelationshipGrain Gate(TestCluster cluster) =>
        cluster.GrainFactory.GetGrain<IEntityRelationshipGrain>(EntityDefinitionGrainSetup.TenantId.ToString("D"));

    public static AddEntityReferenceGrainCommand Add(Guid targetId, string targetName, string? schemaName = null) => new()
    {
        SchemaName = schemaName,
        ReferenceType = "ManyToOne",
        RelatedEntityDefinitionId = targetId,
        RelatedEntitySchemaName = targetName.ToLowerInvariant(),
        RelatedEntityDisplayName = targetName
    };

    public static AddEntityReferenceGrainCommand Named(this AddEntityReferenceGrainCommand command) => command with
    {
        Name = "Buyer",
        Description = "Who pays",
        ReverseName = "Paid orders",
        ReverseDescription = "Orders to pay",
        RequestedReverseSchemaName = "paidOrderIds"
    };

    public static UpdateEntityReferenceGrainCommand Update(long eTag, string schemaName) => new()
    {
        ETag = eTag,
        SchemaName = schemaName,
        Name = "Payer",
        Description = "Pays the bill",
        ReverseName = "Bills",
        ReverseDescription = "Bills to pay"
    };

    public static async Task<EntityReferenceGrainDto> SideAsync(IEntityDefinitionGrain grain, string schemaName) =>
        (await grain.GetAsync())!.References.Single(side => side.SchemaName == schemaName);

    public static async Task<long> ETagAsync(IEntityDefinitionGrain grain) => (await grain.GetAsync())!.ETag;
}