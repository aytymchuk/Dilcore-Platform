using Orleans.TestingHost;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>Builds the entities and relationships the relationship tests start from.</summary>
internal static class EntityReferencePairs
{
    public static async Task<(IEntityDefinitionGrain Grain, Guid Id)> CreateEntityAsync(TestCluster cluster, string name)
    {
        var id = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(cluster, id);
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: name));
        return (grain, id);
    }

    public static EntityReferenceGrainParameter Parameter(Guid targetId, string type, string? schemaName = null) =>
        new() { RelatedEntityDefinitionId = targetId, ReferenceType = type, SchemaName = schemaName };

    /// <summary>One side only, as it was saved before ownership: no owner, and a reverse name only if given.</summary>
    public static Task<EntityDefinitionGrainResult> AddOldSideAsync(
        IEntityDefinitionGrain grain,
        Guid relatedId,
        string schemaName,
        string? reverseSchemaName = null) =>
        grain.AddReferenceAsync(new AddEntityReferenceGrainCommand
        {
            SchemaName = schemaName,
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = relatedId,
            RelatedEntitySchemaName = "related",
            ReverseSchemaName = reverseSchemaName,
            SkipReverseReference = true
        });

    public static async Task<string[]> ReadNamesAsync(IEntityDefinitionGrain grain)
    {
        var entity = await grain.GetAsync();
        return entity!.References.Select(SchemaNameOf).ToArray();
    }

    public static Task<EntityDefinitionGrainResult> RemoveAsync(TestCluster cluster, Guid entityId, string schemaName) =>
        EntityDefinitionGrainSetup.GetGate(cluster).RemoveAsync(
            entityId, new RemoveEntityReferenceGrainCommand { SchemaName = schemaName });

    public static string SchemaNameOf(EntityReferenceGrainDto reference) => reference.SchemaName;

    public static string? ReverseSchemaNameOf(EntityReferenceGrainDto reference) => reference.ReverseSchemaName;

    public static bool? OwnsLinkOf(EntityReferenceGrainDto reference) => reference.OwnsLink;
}