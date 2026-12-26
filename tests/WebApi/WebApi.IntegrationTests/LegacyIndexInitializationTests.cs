using Dilcore.Blueprints.Store;
using Dilcore.Identity.Store;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.DependencyInjection;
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
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        var data = LegacyIndexSeedData.Create();

        await SeedLegacyIndexesAsync(client, data);
        await RunInitializersAsync(data.StorageIdentifier);
        await AssertIndexesAndReuseAsync(client, data);
    }

    private static async Task SeedLegacyIndexesAsync(MongoClient client, LegacyIndexSeedData data)
    {
        await SeedLegacyUserIndexesAsync(client, data.ReusedEmail);
        await SeedLegacyTenantIndexAsync(client, data.ReusedSystemName);
        await SeedLegacyBlueprintIndexesAsync(client, data.StorageIdentifier, data.ReusedSchemaName);
    }

    private static async Task RunInitializersAsync(string storageIdentifier)
    {
        using var host = BuildInitializerHost(storageIdentifier);
        await host.StartAsync();
        await EnsureBlueprintIndexesAsync(host, storageIdentifier);
        await host.StopAsync();
    }

    private static IHost BuildInitializerHost(string storageIdentifier)
    {
        var builder = Host.CreateApplicationBuilder();
        RegisterInitializerServices(builder, storageIdentifier);
        return builder.Build();
    }

    private static void RegisterInitializerServices(HostApplicationBuilder builder, string storageIdentifier)
    {
        var connectionString = TestContainerFixture.MongoDbConnectionString;
        builder.Services.AddSingleton<ITenantContextResolver>(new FixedTenantContextResolver(storageIdentifier));
        builder.Services.AddMongoDb(ConfigureMongo);

        void ConfigureMongo(IMongoDbBuilder mongo)
        {
            mongo
                .AddCluster("primary", ConfigureCluster)
                .AddIdentityDatabase("primary")
                .AddTenancyDatabase("primary")
                .AddBlueprintsDatabase("primary");
        }

        void ConfigureCluster(IMongoClusterBuilder cluster) => cluster.UseConnectionString(connectionString);
        builder.Services.AddHostedService<UserCollectionIndexInitializer>();
        builder.Services.AddHostedService<TenantCollectionIndexInitializer>();
        builder.Services.AddSingleton<BlueprintsIndexInitializer>();
    }

    private static async Task EnsureBlueprintIndexesAsync(IHost host, string storageIdentifier)
    {
        using var scope = host.Services.CreateScope();
        var collectionFactory = scope.ServiceProvider.GetRequiredService<IMongoDbCollectionFactory>();
        var initializer = host.Services.GetRequiredService<BlueprintsIndexInitializer>();
        var result = await initializer.EnsureAsync(storageIdentifier, collectionFactory, CancellationToken.None);
        result.IsSuccess.Should().BeTrue();
    }

    private static async Task AssertIndexesAndReuseAsync(MongoClient client, LegacyIndexSeedData data)
    {
        await AssertUserIndexesAndReuseAsync(client, data.ReusedEmail);
        await AssertTenantIndexesAndReuseAsync(client, data.ReusedSystemName);
        await AssertBlueprintIndexesAndReuseAsync(client, data.StorageIdentifier, data.ReusedSchemaName);
    }

    private static async Task SeedLegacyUserIndexesAsync(MongoClient client, string email)
    {
        var users = GetUsers(client);
        await CreateLegacyUserIndexesAsync(users);
        await users.InsertOneAsync(LegacyIndexDocuments.DeletedUser(email));
    }

    private static async Task CreateLegacyUserIndexesAsync(IMongoCollection<BsonDocument> users)
    {
        await users.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("identityId"),
            new CreateIndexOptions { Unique = true }));
        await users.Indexes.CreateOneAsync(CreateLegacyEmailIndex());
    }

    private static CreateIndexModel<BsonDocument> CreateLegacyEmailIndex()
    {
        return new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("email"),
            new CreateIndexOptions
            {
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary)
            });
    }

    private static async Task SeedLegacyTenantIndexAsync(MongoClient client, string systemName)
    {
        var tenants = GetTenants(client);
        await tenants.Indexes.CreateOneAsync(CreateLegacySystemNameIndex());
        await tenants.InsertOneAsync(LegacyIndexDocuments.DeletedTenant(systemName));
    }

    private static CreateIndexModel<BsonDocument> CreateLegacySystemNameIndex()
    {
        return new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("systemName"),
            new CreateIndexOptions
            {
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary)
            });
    }

    private static async Task SeedLegacyBlueprintIndexesAsync(
        MongoClient client,
        string storageIdentifier,
        string schemaName)
    {
        var definitions = GetDefinitions(client, storageIdentifier);
        await CreateLegacyBlueprintIndexesAsync(definitions);
        await definitions.InsertOneAsync(LegacyIndexDocuments.DeletedDefinition(schemaName));
    }

    private static async Task CreateLegacyBlueprintIndexesAsync(IMongoCollection<BsonDocument> definitions)
    {
        await definitions.Indexes.CreateOneAsync(CreateLegacySchemaNameIndex());
        await definitions.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("displayName")));
        await definitions.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("metadata.tags")));
    }

    private static CreateIndexModel<BsonDocument> CreateLegacySchemaNameIndex()
    {
        return new CreateIndexModel<BsonDocument>(
            Builders<BsonDocument>.IndexKeys.Ascending("schemaName"),
            new CreateIndexOptions
            {
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary)
            });
    }

    private static async Task AssertUserIndexesAndReuseAsync(MongoClient client, string email)
    {
        var users = GetUsers(client);
        AssertUserIndexNames(await ListIndexNamesAsync(users));
        await InsertActiveUserAsync(users, email);
    }

    private static void AssertUserIndexNames(List<string> names)
    {
        names.Should().NotContain("identityId_1");
        names.Should().NotContain("email_1");
        names.Should().Contain("users_identity_id");
        names.Should().Contain("users_email");
    }

    private static async Task InsertActiveUserAsync(IMongoCollection<BsonDocument> users, string email)
    {
        Func<Task> insert = InsertActiveUserDocumentAsync;
        await insert.Should().NotThrowAsync();

        Task InsertActiveUserDocumentAsync() => users.InsertOneAsync(LegacyIndexDocuments.ActiveUser(email));
    }

    private static async Task AssertTenantIndexesAndReuseAsync(MongoClient client, string systemName)
    {
        var tenants = GetTenants(client);
        AssertTenantIndexNames(await ListIndexNamesAsync(tenants));
        await InsertActiveTenantAsync(tenants, systemName);
    }

    private static void AssertTenantIndexNames(List<string> names)
    {
        names.Should().NotContain("systemName_1");
        names.Should().Contain("tenants_system_name");
    }

    private static async Task InsertActiveTenantAsync(IMongoCollection<BsonDocument> tenants, string systemName)
    {
        Func<Task> insert = InsertActiveTenantDocumentAsync;
        await insert.Should().NotThrowAsync();

        Task InsertActiveTenantDocumentAsync() => tenants.InsertOneAsync(LegacyIndexDocuments.ActiveTenant(systemName));
    }

    private static async Task AssertBlueprintIndexesAndReuseAsync(
        MongoClient client,
        string storageIdentifier,
        string schemaName)
    {
        var definitions = GetDefinitions(client, storageIdentifier);
        AssertBlueprintIndexNames(await ListIndexNamesAsync(definitions));
        await InsertActiveDefinitionAsync(definitions, schemaName);
    }

    private static void AssertBlueprintIndexNames(List<string> names)
    {
        names.Should().NotContain("schemaName_1");
        names.Should().Contain("entity_definitions_schema_name");
        names.Should().Contain("displayName_1");
        names.Should().Contain("metadata.tags_1");
        names.Should().NotContain("entity_definitions_display_name");
        names.Should().NotContain("entity_definitions_metadata_tags");
    }

    private static async Task InsertActiveDefinitionAsync(
        IMongoCollection<BsonDocument> definitions,
        string schemaName)
    {
        Func<Task> insert = InsertActiveDefinitionDocumentAsync;
        await insert.Should().NotThrowAsync();

        Task InsertActiveDefinitionDocumentAsync() =>
            definitions.InsertOneAsync(LegacyIndexDocuments.ActiveDefinition(schemaName));
    }

    private static IMongoCollection<BsonDocument> GetUsers(MongoClient client)
    {
        return client.GetDatabase(Identity.Store.MongoDbExtensions.DatabaseName)
            .GetCollection<BsonDocument>(Identity.Store.MongoDbExtensions.UsersCollectionName);
    }

    private static IMongoCollection<BsonDocument> GetTenants(MongoClient client)
    {
        return client.GetDatabase(Tenancy.Store.MongoDbExtensions.DatabaseName)
            .GetCollection<BsonDocument>(Tenancy.Store.MongoDbExtensions.TenantsCollectionName);
    }

    private static IMongoCollection<BsonDocument> GetDefinitions(MongoClient client, string storageIdentifier)
    {
        return client.GetDatabase($"{storageIdentifier}_{Blueprints.Store.MongoDbExtensions.DatabaseName}")
            .GetCollection<BsonDocument>(Blueprints.Store.MongoDbExtensions.EntityDefinitionsCollectionName);
    }

    private static async Task<List<string>> ListIndexNamesAsync(IMongoCollection<BsonDocument> collection)
    {
        var cursor = await collection.Indexes.ListAsync();
        var indexes = await cursor.ToListAsync();
        return indexes.Select(GetIndexName).ToList();
    }

    private static string GetIndexName(BsonDocument index) => index["name"].AsString;
}
