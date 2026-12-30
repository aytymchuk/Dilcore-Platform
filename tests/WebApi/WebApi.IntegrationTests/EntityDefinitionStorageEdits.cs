using Dilcore.Blueprints.Store;
using Dilcore.Tenancy.Actors.Abstractions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>Changes a stored definition in a way the API does not allow.</summary>
internal static class EntityDefinitionStorageEdits
{
    public static async Task SetBaseAsync(CustomWebApplicationFactory factory, string tenantId, Guid id, Guid baseId)
    {
        using var scope = factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var tenant = await grainFactory.GetGrain<ITenantGrain>(tenantId).GetAsync();
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        var database = client.GetDatabase($"{tenant!.StorageIdentifier}_{MongoDbExtensions.DatabaseName}");
        var collection = database.GetCollection<BsonDocument>(MongoDbExtensions.EntityDefinitionsCollectionName);

        var filter = Builders<BsonDocument>.Filter.Eq("_id", ToBinary(id));
        var update = Builders<BsonDocument>.Update.Set("extendsEntityId", ToBinary(baseId));
        var changed = await collection.UpdateOneAsync(filter, update);
        changed.ModifiedCount.ShouldBe(1);

        // The grain holds the definition in memory, so it has to read the changed document again.
        await grainFactory.GetGrain<IManagementGrain>(0).ForceActivationCollection(TimeSpan.Zero);
    }

    private static BsonBinaryData ToBinary(Guid id) => new(id, GuidRepresentation.Standard);
}