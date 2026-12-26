using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Actors.Tests.Storage;

internal static class BlueprintDefinitionStorageTestData
{
    public static EntityDefinition CreateEntity(Guid id, long eTag = 1)
    {
        return new EntityDefinition(fields: null)
        {
            Id = id,
            ETag = eTag,
            SchemaName = "myEntity",
            DisplayName = "My Entity"
        };
    }

    public static EntityDefinitionState CreateState(Guid id, long eTag = 1)
    {
        return new EntityDefinitionState
        {
            Id = id,
            ETag = eTag,
            SchemaName = "myEntity",
            DisplayName = "My Entity"
        };
    }
}
