using Dilcore.Data.Core.Abstractions;
using Dilcore.MongoDB.DependencyInjection;
using Dilcore.MongoDB.Extensions;
using Dilcore.MongoDB.NewtonsoftJson;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using DotNet.Testcontainers.Builders;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Shouldly;
using Testcontainers.MongoDb;

namespace Dilcore.Data.Store.Tests;

/// <summary>Stores records in a real MongoDB and reads the documents back with the driver.</summary>
[TestFixture]
public class RecordStorageTests
{
    private const string Cluster = "primary";

    private const string Values = """
        {
          "name": "Acme",
          "note": "2026-05-01T10:00:00+02:00",
          "nothing": null,
          "active": true,
          "total": { "$numberDecimal": "12345678901234567.89" },
          "since": { "$date": "2026-05-01T10:00:00.123Z" },
          "owner": { "$uuid": "0198a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b" },
          "address": { "city": "Kyiv", "moved": { "$date": "2026-01-02T00:00:00Z" } },
          "lines": [ { "amount": { "$numberDecimal": "0.10" } }, { "amount": { "$numberDecimal": "2" } } ]
        }
        """;

    private static readonly DateTimeOffset Now = new(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly SwitchableTenant _tenant = new();
    private MongoDbContainer _mongo = null!;
    private ServiceProvider _services = null!;
    private MongoClient _driver = null!;
    private string _first = null!;
    private string _second = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        try
        {
            _mongo = new MongoDbBuilder("mongo:8.0").Build();
            await _mongo.StartAsync();
        }
        catch (DockerUnavailableException)
        {
            Assert.Ignore("Docker is not available. Start Docker to run the storage tests.");
        }

        _driver = new MongoClient(_mongo.GetConnectionString());
        _services = BuildServices();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        _driver?.Dispose();
        if (_services is { })
        {
            await _services.DisposeAsync();
        }

        if (_mongo is { })
        {
            await _mongo.DisposeAsync();
        }
    }

    [SetUp]
    public void SetUp()
    {
        _first = $"first{Guid.CreateVersion7():N}";
        _second = $"second{Guid.CreateVersion7():N}";
        _tenant.SwitchTo(_first);
    }

    [Test]
    public async Task InsertAsync_ShouldStoreAFlatDocumentWithSystemFields()
    {
        // Arrange
        var request = NewRequest();

        // Act
        await InsertAsync(request);

        // Assert
        var stored = await SingleAsync(_first);
        stored.Names.ShouldBe(
            ["_id", "eTag", "createdAt", "updatedAt", "name", "note", "nothing", "active", "total", "since", "owner", "address", "lines"]);
        stored["_id"].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard).ShouldBe(request.Id);
        stored["eTag"].BsonType.ShouldBe(BsonType.Int64);
        stored["createdAt"].ToUniversalTime().ShouldBe(Now.UtcDateTime);
        stored["updatedAt"].BsonType.ShouldBe(BsonType.DateTime);
    }

    [Test]
    public async Task InsertAsync_ShouldStoreEveryValueWithItsOwnType()
    {
        // Act
        await InsertAsync(NewRequest());

        // Assert
        var stored = await SingleAsync(_first);
        stored["name"].AsString.ShouldBe("Acme");
        stored["note"].AsString.ShouldBe("2026-05-01T10:00:00+02:00");
        stored["nothing"].BsonType.ShouldBe(BsonType.Null);
        stored["active"].BsonType.ShouldBe(BsonType.Boolean);
        stored["total"].AsDecimal.ShouldBe(12345678901234567.89m);
        stored["since"].ToUniversalTime().ShouldBe(Now.UtcDateTime.AddMilliseconds(123));
        stored["owner"].AsBsonBinaryData.SubType.ShouldBe(BsonBinarySubType.UuidStandard);
    }

    [Test]
    public async Task InsertAsync_ShouldKeepTheTypesOfNestedObjectsAndArrays()
    {
        // Act
        await InsertAsync(NewRequest());

        // Assert
        var stored = await SingleAsync(_first);
        stored["address"]["city"].BsonType.ShouldBe(BsonType.String);
        stored["address"]["moved"].BsonType.ShouldBe(BsonType.DateTime);
        stored["lines"].AsBsonArray.Count.ShouldBe(2);
        stored["lines"][0]["amount"].BsonType.ShouldBe(BsonType.Decimal128);
        stored["lines"][1]["amount"].AsDecimal.ShouldBe(2m);
    }

    [Test]
    public async Task InsertAsync_ShouldWriteToTheDatabaseOfTheCurrentTenant()
    {
        // Arrange
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var first = NewRequest();
        var second = NewRequest();

        // Act
        await repository.InsertAsync(first);
        _tenant.SwitchTo(_second);
        await repository.InsertAsync(second);

        // Assert
        IdOf(await SingleAsync(_first)).ShouldBe(first.Id);
        IdOf(await SingleAsync(_second)).ShouldBe(second.Id);
    }

    [Test]
    public async Task UpdateAsync_ShouldReplaceTheRecordAndKeepItsTypes()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        var found = (await FindAsync("customer", request.Id)).ShouldNotBeNull();
        found.Record["name"] = "Changed";

        // Act
        var result = await UpdateAsync(request with { ETag = 2, UpdatedAt = Now.AddHours(1), Record = found.Record }, 1);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var stored = await SingleAsync(_first);
        stored.Contains("id").ShouldBeFalse();
        stored["name"].AsString.ShouldBe("Changed");
        stored["eTag"].AsInt64.ShouldBe(2L);
        stored["updatedAt"].ToUniversalTime().ShouldBe(Now.UtcDateTime.AddHours(1));
        AssertKeptTypes(stored);
    }

    private static void AssertKeptTypes(BsonDocument stored)
    {
        stored["total"].BsonType.ShouldBe(BsonType.Decimal128);
        stored["address"]["moved"].BsonType.ShouldBe(BsonType.DateTime);
        stored["owner"].AsBsonBinaryData.SubType.ShouldBe(BsonBinarySubType.UuidStandard);
    }

    [Test]
    public async Task UpdateAsync_WithAnOldETag_ShouldBeAConflictAndChangeNothing()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        await UpdateAsync(request with { ETag = 2 }, 1);

        // Act
        var result = await UpdateAsync(request with { ETag = 3, Record = Read("""{"name":"Late"}""") }, 1);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        (await SingleAsync(_first))["name"].AsString.ShouldBe("Acme");
    }

    [Test]
    public async Task UpdateAsync_InAnotherTenant_ShouldNotTouchTheRecord()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        _tenant.SwitchTo(_second);

        // Act
        var result = await UpdateAsync(request with { ETag = 2 }, 1);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        (await SingleAsync(_first))["eTag"].AsInt64.ShouldBe(1L);
    }

    [Test]
    public async Task HasAnyAsync_ShouldSeeOnlyTheRecordsOfTheCurrentTenant()
    {
        // Arrange
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        await repository.InsertAsync(NewRequest());

        // Act
        var own = await repository.HasAnyAsync("customer");
        _tenant.SwitchTo(_second);
        var other = await repository.HasAnyAsync("customer");

        // Assert
        own.Value.ShouldBeTrue();
        other.Value.ShouldBeFalse();
    }

    [Test]
    public async Task InsertAsync_AnIdOfAnotherEntity_ShouldBeAConflictAndStoreNothing()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);

        // Act
        var result = await TryInsertAsync(request with { EntitySchemaName = "order" });

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        (await CountAsync(_first, "order")).ShouldBe(0);
    }

    [Test]
    public async Task InsertAsync_OneIdForTwoEntitiesAtOnce_ShouldStoreOneRecord()
    {
        // Arrange
        var request = NewRequest();

        // Act
        var results = await Task.WhenAll(
            TryInsertAsync(request), TryInsertAsync(request with { EntitySchemaName = "order" }));

        // Assert
        results.Count(IsStored).ShouldBe(1);
        (await CountAsync(_first, "customer") + await CountAsync(_first, "order")).ShouldBe(1);
    }

    [Test]
    public async Task InsertAsync_AnIdOfAnotherTenant_ShouldBeStored()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        _tenant.SwitchTo(_second);

        // Act
        var result = await TryInsertAsync(request with { EntitySchemaName = "order" });

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task InsertAsync_AfterAFailedInsert_ShouldKeepTheIdForTheSameEntity()
    {
        // Arrange: the id is claimed, then the collection refuses the record.
        var request = NewRequest();
        await RefuseEveryRecordAsync(_first, "customer");
        var failed = await TryInsertAsync(request);
        await Records(_first, "customer").Database.DropCollectionAsync("customer");

        // Act
        var other = await TryInsertAsync(request with { EntitySchemaName = "order" });
        var retried = await TryInsertAsync(request);

        // Assert
        failed.Errors.ShouldHaveSingleItem().ShouldBeOfType<UnexpectedError>();
        other.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        retried.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task FindAsync_ShouldAnswerTheValuesAsInsertDid()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);

        // Act
        var found = await FindAsync("customer", request.Id);

        // Assert
        var stored = found.ShouldNotBeNull();
        stored.ETag.ShouldBe(1L);
        stored.CreatedAt.ShouldBe(Now);
        stored.UpdatedAt.ShouldBe(Now);
        stored.Record.Properties().First().Name.ShouldBe("id");
        stored.Record["id"]!.Value<string>().ShouldBe(request.Id.ToString("D"));
        stored.Record.Remove("id");
        stored.Record.ToString(Formatting.None).ShouldBe(request.Record.ToString(Formatting.None));
    }

    [Test]
    public async Task FindAsync_ShouldReadADateBefore1970()
    {
        // Arrange
        var request = NewRequest() with { Record = Read("""{"since":{"$date":"1900-02-03T04:05:06.007Z"}}""") };
        await InsertAsync(request);

        // Act
        var found = await FindAsync("customer", request.Id);

        // Assert
        found.ShouldNotBeNull().Record["since"]!["$date"]!.Value<string>().ShouldBe("1900-02-03T04:05:06.007Z");
    }

    [Test]
    public async Task FindAsync_ShouldNotFindAnotherId_AnotherEntity_OrAnotherTenantsRecord()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);

        // Act
        var otherId = await FindAsync("customer", Guid.CreateVersion7());
        var otherEntity = await FindAsync("order", request.Id);
        _tenant.SwitchTo(_second);
        var otherTenant = await FindAsync("customer", request.Id);

        // Assert
        otherId.ShouldBeNull();
        otherEntity.ShouldBeNull();
        otherTenant.ShouldBeNull();
    }

    [Test]
    public async Task InsertAsync_WithoutATenant_ShouldStoreNothing()
    {
        // Arrange
        var before = await DatabaseNamesAsync();
        var tenantless = new SwitchableTenant();
        await using var services = BuildServices(tenantless);
        using var scope = services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();

        // Act
        var result = await repository.InsertAsync(NewRequest());

        // Assert
        result.IsFailed.ShouldBeTrue();
        (await DatabaseNamesAsync()).ShouldBe(before, ignoreOrder: true);
    }

    [Test]
    public async Task DeleteAsync_ShouldRemoveTheRecordAndItsIdClaim()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);

        // Act
        var result = await DeleteAsync("customer", request.Id, 1);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await CountAsync(_first, "customer")).ShouldBe(0);
        (await CountAsync(_first, "_recordIds")).ShouldBe(0);
    }

    [Test]
    public async Task DeleteAsync_ShouldFreeTheIdForAnotherEntity()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        await DeleteAsync("customer", request.Id, 1);

        // Act
        var result = await TryInsertAsync(request with { EntitySchemaName = "order" });

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task DeleteAsync_WithAnOldETag_ShouldBeAConflictAndKeepTheRecordAndItsClaim()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        await UpdateAsync(request with { ETag = 2 }, 1);

        // Act
        var result = await DeleteAsync("customer", request.Id, 1);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        (await CountAsync(_first, "customer")).ShouldBe(1);
        (await CountAsync(_first, "_recordIds")).ShouldBe(1);
    }

    [Test]
    public async Task DeleteAsync_InAnotherTenant_ShouldNotTouchTheRecord()
    {
        // Arrange
        var request = NewRequest();
        await InsertAsync(request);
        _tenant.SwitchTo(_second);

        // Act
        var result = await DeleteAsync("customer", request.Id, 1);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        (await CountAsync(_first, "customer")).ShouldBe(1);
        (await CountAsync(_first, "_recordIds")).ShouldBe(1);
    }

    private async Task<Result> DeleteAsync(string entity, Guid id, long eTag)
    {
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        return await repository.DeleteAsync(entity, id, eTag);
    }

    private static Guid IdOf(BsonDocument document) =>
        document["_id"].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard);

    private static WriteRecordRequest NewRequest() =>
        new("customer", Guid.CreateVersion7(), 1L, Now, Now, Read(Values));

    private static JObject Read(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    private async Task InsertAsync(WriteRecordRequest request)
    {
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var result = await repository.InsertAsync(request);
        result.IsSuccess.ShouldBeTrue();
    }

    private static bool IsStored(Result<JObject> result) => result.IsSuccess;

    private async Task<Result> UpdateAsync(WriteRecordRequest request, long replacedETag)
    {
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        return await repository.UpdateAsync(request, replacedETag);
    }

    private async Task<Result<JObject>> TryInsertAsync(WriteRecordRequest request)
    {
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        return await repository.InsertAsync(request);
    }

    private Task RefuseEveryRecordAsync(string storagePrefix, string entity)
    {
        var database = _driver.GetDatabase(DataStorageNames.DatabaseName(storagePrefix));
        var options = new CreateCollectionOptions<BsonDocument>
        {
            Validator = Builders<BsonDocument>.Filter.Exists("neverStored")
        };
        return database.CreateCollectionAsync(entity, options);
    }

    private IMongoCollection<BsonDocument> Records(string storagePrefix, string entity) =>
        _driver.GetDatabase(DataStorageNames.DatabaseName(storagePrefix)).GetCollection<BsonDocument>(entity);

    private Task<long> CountAsync(string storagePrefix, string entity) =>
        Records(storagePrefix, entity).CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);

    private async Task<StoredRecord?> FindAsync(string entity, Guid id)
    {
        using var scope = _services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var result = await repository.FindAsync(entity, id);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private async Task<BsonDocument> SingleAsync(string storagePrefix)
    {
        var database = _driver.GetDatabase(DataStorageNames.DatabaseName(storagePrefix));
        var records = database.GetCollection<BsonDocument>("customer");
        return await records.Find(FilterDefinition<BsonDocument>.Empty).SingleAsync();
    }

    private async Task<List<string>> DatabaseNamesAsync()
    {
        using var names = await _driver.ListDatabaseNamesAsync();
        return await names.ToListAsync();
    }

    private ServiceProvider BuildServices() => BuildServices(_tenant);

    // The same registrations as the API host has for the Data module.
    private ServiceProvider BuildServices(ITenantContextResolver tenant)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(tenant);
        services.AddMongoDb(ConfigureMongo);
        services.AddNewtonsoftJsonDocuments();
        services.AddDataStore();
        return services.BuildServiceProvider();

        void ConfigureMongo(IMongoDbBuilder mongo) =>
            mongo.AddCluster(Cluster, ConfigureCluster).AddDataDatabase(Cluster);

        void ConfigureCluster(IMongoClusterBuilder cluster) =>
            cluster.UseConnectionString(_mongo.GetConnectionString());
    }
}