using MongoDB.Bson;

namespace Dilcore.WebApi.IntegrationTests;

internal static class LegacyIndexDocuments
{
    public static BsonBinaryData NewId()
    {
        return new BsonBinaryData(Guid.NewGuid(), GuidRepresentation.Standard);
    }

    public static BsonDocument DeletedUser(string email)
    {
        return User(email, $"legacy-{Guid.NewGuid():N}", "Legacy", isDeleted: true);
    }

    public static BsonDocument ActiveUser(string email)
    {
        return User(email, $"legacy-active-{Guid.NewGuid():N}", "Active", isDeleted: false);
    }

    public static BsonDocument DeletedTenant(string systemName)
    {
        return Tenant(systemName, $"legacy-{Guid.NewGuid():N}", "Legacy Tenant", isDeleted: true);
    }

    public static BsonDocument ActiveTenant(string systemName)
    {
        return Tenant(systemName, $"legacy-active-{Guid.NewGuid():N}", "Active Tenant", isDeleted: false);
    }

    public static BsonDocument DeletedDefinition(string schemaName)
    {
        return Definition(schemaName, "Legacy Entity", isDeleted: true);
    }

    public static BsonDocument ActiveDefinition(string schemaName)
    {
        return Definition(schemaName, "Active Entity", isDeleted: false);
    }

    private static BsonDocument User(string email, string identityId, string firstName, bool isDeleted)
    {
        return new BsonDocument
        {
            ["_id"] = NewId(),
            ["identityId"] = identityId,
            ["email"] = email,
            ["firstName"] = firstName,
            ["lastName"] = "User",
            ["isDeleted"] = isDeleted,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow,
            ["tenants"] = new BsonArray()
        };
    }

    private static BsonDocument Tenant(string systemName, string storageIdentifier, string name, bool isDeleted)
    {
        return new BsonDocument
        {
            ["_id"] = NewId(),
            ["storageIdentifier"] = storageIdentifier,
            ["systemName"] = systemName,
            ["name"] = name,
            ["createdById"] = "legacy-user",
            ["isDeleted"] = isDeleted,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow
        };
    }

    private static BsonDocument Definition(string schemaName, string displayName, bool isDeleted)
    {
        return new BsonDocument
        {
            ["_id"] = NewId(),
            ["schemaName"] = schemaName,
            ["displayName"] = displayName,
            ["isDeleted"] = isDeleted,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow,
            ["fields"] = new BsonArray(),
            ["references"] = new BsonArray(),
            ["metadata"] = new BsonDocument("tags", new BsonArray())
        };
    }
}
