using Dilcore.Blueprints.Store;
using Dilcore.Identity.Store;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Extensions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Tenancy.Store;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
[NonParallelizable]
public class LegacyIndexInitializationTests
{
    [Test]
    public async Task Initialization_WhenLegacyIndexesExist_DropsThemAndAllowsSoftDeletedReuse()
    {
        var connectionString = TestContainerFixture.MongoDbConnectionString;
        var client = new MongoClient(connectionString);
        var storageIdentifier = $"legacy{Guid.NewGuid():N}";
        var reusedEmail = $"legacy-{Guid.NewGuid():N}@example.com";
        var reusedSystemName = $"legacy-{Guid.NewGuid():N}";
        var reusedSchemaName = $"legacy{Guid.NewGuid():N}";

        await SeedLegacyUserIndexesAsync(client, reusedEmail);
        await SeedLegacyTenantIndexAsync(client, reusedSystemName);
        await SeedLegacyBlueprintIndexesAsync(client, storageIdentifier, reusedSchemaName);

        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddSingleton<ITenantContextResolver>(new FixedTenantContextResolver(storageIdentifier));
        builder.Services.AddMongoDb(mongo => mongo
            .AddCluster("primary", cluster => cluster.UseConnectionString(connectionString))
            .AddIdentityDatabase("primary")
            .AddTenancyDatabase("primary")
            .AddBlueprintsDatabase("primary"));
        builder.Services.AddHostedService<UserCollectionIndexInitializer>();
        builder.Services.AddHostedService<TenantCollectionIndexInitializer>();
        builder.Services.AddSingleton<BlueprintsIndexInitializer>();

        using var host = builder.Build();
        await host.StartAsync();

        using (var scope = host.Services.CreateScope())
        {
            var collectionFactory = scope.ServiceProvider.GetRequiredService<IMongoDbCollectionFactory>();
            var initializer = host.Services.GetRequiredService<BlueprintsIndexInitializer>();
            var result = await initializer.EnsureAsync(storageIdentifier, collectionFactory, CancellationToken.None);
            result.IsSuccess.Should().BeTrue();
        }

        await host.StopAsync();

        await AssertUserIndexesAndReuseAsync(client, reusedEmail);
        await AssertTenantIndexesAndReuseAsync(client, reusedSystemName);
        await AssertBlueprintIndexesAndReuseAsync(client, storageIdentifier, reusedSchemaName);
    }

    private static async Task SeedLegacyUserIndexesAsync(IMongoClient client, string email)
    {
        var users = client.GetDatabase(Identity.Store.MongoDbExtensions.DatabaseName)
            .GetCollection<BsonDocument>(Identity.Store.MongoDbExtensions.UsersCollectionName);

        await users.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("identityId"),
            new CreateIndexOptions { Unique = true }));
        await users.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("email"),
            new CreateIndexOptions
            {
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary)
            }));

        await users.InsertOneAsync(new BsonDocument
        {
            ["_id"] = NewId(),
            ["identityId"] = $"legacy-{Guid.NewGuid():N}",
            ["email"] = email,
            ["firstName"] = "Legacy",
            ["lastName"] = "User",
            ["isDeleted"] = true,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow,
            ["tenants"] = new BsonArray()
        });
    }

    private static async Task SeedLegacyTenantIndexAsync(IMongoClient client, string systemName)
    {
        var tenants = client.GetDatabase(Tenancy.Store.MongoDbExtensions.DatabaseName)
            .GetCollection<BsonDocument>(Tenancy.Store.MongoDbExtensions.TenantsCollectionName);

        await tenants.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("systemName"),
            new CreateIndexOptions
            {
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary)
            }));

        await tenants.InsertOneAsync(new BsonDocument
        {
            ["_id"] = NewId(),
            ["storageIdentifier"] = $"legacy-{Guid.NewGuid():N}",
            ["systemName"] = systemName,
            ["name"] = "Legacy Tenant",
            ["createdById"] = "legacy-user",
            ["isDeleted"] = true,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow
        });
    }

    private static async Task SeedLegacyBlueprintIndexesAsync(
        IMongoClient client,
        string storageIdentifier,
        string schemaName)
    {
        var definitions = client.GetDatabase($"{storageIdentifier}_{Blueprints.Store.MongoDbExtensions.DatabaseName}")
            .GetCollection<BsonDocument>(Blueprints.Store.MongoDbExtensions.EntityDefinitionsCollectionName);

        await definitions.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("schemaName"),
            new CreateIndexOptions
            {
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary)
            }));
        await definitions.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("displayName")));
        await definitions.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("metadata.tags")));

        await definitions.InsertOneAsync(new BsonDocument
        {
            ["_id"] = NewId(),
            ["schemaName"] = schemaName,
            ["displayName"] = "Legacy Entity",
            ["isDeleted"] = true,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow,
            ["fields"] = new BsonArray(),
            ["references"] = new BsonArray(),
            ["metadata"] = new BsonDocument("tags", new BsonArray())
        });
    }

    private static async Task AssertUserIndexesAndReuseAsync(IMongoClient client, string email)
    {
        var users = client.GetDatabase(Identity.Store.MongoDbExtensions.DatabaseName)
            .GetCollection<BsonDocument>(Identity.Store.MongoDbExtensions.UsersCollectionName);
        var names = await ListIndexNamesAsync(users);

        names.Should().NotContain("identityId_1");
        names.Should().NotContain("email_1");
        names.Should().Contain("users_identity_id");
        names.Should().Contain("users_email");

        var insert = async () => await users.InsertOneAsync(new BsonDocument
        {
            ["_id"] = NewId(),
            ["identityId"] = $"legacy-active-{Guid.NewGuid():N}",
            ["email"] = email,
            ["firstName"] = "Active",
            ["lastName"] = "User",
            ["isDeleted"] = false,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow,
            ["tenants"] = new BsonArray()
        });

        await insert.Should().NotThrowAsync();
    }

    private static async Task AssertTenantIndexesAndReuseAsync(IMongoClient client, string systemName)
    {
        var tenants = client.GetDatabase(Tenancy.Store.MongoDbExtensions.DatabaseName)
            .GetCollection<BsonDocument>(Tenancy.Store.MongoDbExtensions.TenantsCollectionName);
        var names = await ListIndexNamesAsync(tenants);

        names.Should().NotContain("systemName_1");
        names.Should().Contain("tenants_system_name");

        var insert = async () => await tenants.InsertOneAsync(new BsonDocument
        {
            ["_id"] = NewId(),
            ["storageIdentifier"] = $"legacy-active-{Guid.NewGuid():N}",
            ["systemName"] = systemName,
            ["name"] = "Active Tenant",
            ["createdById"] = "legacy-user",
            ["isDeleted"] = false,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow
        });

        await insert.Should().NotThrowAsync();
    }

    private static async Task AssertBlueprintIndexesAndReuseAsync(
        IMongoClient client,
        string storageIdentifier,
        string schemaName)
    {
        var definitions = client.GetDatabase($"{storageIdentifier}_{Blueprints.Store.MongoDbExtensions.DatabaseName}")
            .GetCollection<BsonDocument>(Blueprints.Store.MongoDbExtensions.EntityDefinitionsCollectionName);
        var names = await ListIndexNamesAsync(definitions);

        names.Should().NotContain("schemaName_1");
        names.Should().Contain("entity_definitions_schema_name");
        names.Should().Contain("displayName_1");
        names.Should().Contain("metadata.tags_1");
        names.Should().NotContain("entity_definitions_display_name");
        names.Should().NotContain("entity_definitions_metadata_tags");

        var insert = async () => await definitions.InsertOneAsync(new BsonDocument
        {
            ["_id"] = NewId(),
            ["schemaName"] = schemaName,
            ["displayName"] = "Active Entity",
            ["isDeleted"] = false,
            ["eTag"] = 1L,
            ["createdAt"] = DateTime.UtcNow,
            ["updatedAt"] = DateTime.UtcNow,
            ["fields"] = new BsonArray(),
            ["references"] = new BsonArray(),
            ["metadata"] = new BsonDocument("tags", new BsonArray())
        });

        await insert.Should().NotThrowAsync();
    }

    private static async Task<List<string>> ListIndexNamesAsync(IMongoCollection<BsonDocument> collection)
    {
        var cursor = await collection.Indexes.ListAsync();
        var indexes = await cursor.ToListAsync();
        return indexes.Select(index => index["name"].AsString).ToList();
    }

    private static BsonBinaryData NewId()
    {
        return new BsonBinaryData(Guid.NewGuid(), GuidRepresentation.Standard);
    }

    private sealed class FixedTenantContextResolver : ITenantContextResolver
    {
        private readonly ITenantContext _tenant;

        public FixedTenantContextResolver(string storageIdentifier)
        {
            _tenant = new TenantContext(Guid.NewGuid(), storageIdentifier, storageIdentifier);
        }

        public ITenantContext Resolve()
        {
            return _tenant;
        }

        public bool TryResolve(out ITenantContext? tenantContext)
        {
            tenantContext = _tenant;
            return true;
        }
    }
}
