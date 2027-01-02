using Dilcore.Data.Core.Abstractions;
using Dilcore.MongoDB.DependencyInjection;
using Dilcore.MongoDB.Extensions;
using Dilcore.MongoDB.NewtonsoftJson;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using DotNet.Testcontainers.Builders;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json.Linq;
using Shouldly;
using Testcontainers.MongoDb;

namespace Dilcore.Data.Store.Tests;

/// <summary>Writes links in a MongoDB replica set, which transactions need.</summary>
[TestFixture]
public class RecordLinkStorageTests
{
    private const string Cluster = "primary";

    private static readonly DateTimeOffset Now = new(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly SwitchableTenant _tenant = new();
    private MongoDbContainer _mongo = null!;
    private ServiceProvider _services = null!;
    private AsyncServiceScope _scope;
    private MongoClient _driver = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        try
        {
            _mongo = new MongoDbBuilder("mongo:8.0").WithReplicaSet().Build();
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
        _tenant.SwitchTo($"links{Guid.CreateVersion7():N}");
        _scope = _services.CreateAsyncScope();
    }

    [TearDown]
    public async Task TearDownAsync() => await _scope.DisposeAsync();

    private IRecordRepository Records => _scope.ServiceProvider.GetRequiredService<IRecordRepository>();

    private IRecordLinkRepository Links => _scope.ServiceProvider.GetRequiredService<IRecordLinkRepository>();

    [Test]
    public async Task WriteAsync_ShouldLinkTheRecords_AndRaiseTheirETags()
    {
        // Arrange
        var order = await InsertAsync("order");
        var customer = NewRequest("customer");

        // Act
        var result = await Links.WriteAsync(customer, null, [Orders(order)]);

        // Assert
        result.Value.ShouldBe([order]);
        var holders = await Links.FindLinkingAsync("order", "customerId", [customer.Id]);
        holders.Value.ShouldBe([new LinkHolder(order, customer.Id)]);
        (await Records.FindAsync("order", order)).Value!.ETag.ShouldBeGreaterThan(1);
    }

    [Test]
    public async Task WriteAsync_AMissingRecord_ShouldSaveNothing()
    {
        // Arrange
        var order = await InsertAsync("order");
        var customer = NewRequest("customer");

        // Act
        var result = await Links.WriteAsync(customer, null, [Orders(order, Guid.CreateVersion7())]);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<LinkMissingError>();
        (await Records.FindAsync("customer", customer.Id)).Value.ShouldBeNull();
        (await Records.FindAsync("order", order)).Value!.ETag.ShouldBe(1);
    }

    [Test]
    public async Task WriteAsync_WithAnOldETag_ShouldBeAConflictAndSaveNothing()
    {
        // Arrange
        var order = await InsertAsync("order");
        var customer = NewRequest("customer", await InsertAsync("customer")) with { ETag = 3 };

        // Act
        var result = await Links.WriteAsync(customer, 2, [Orders(order)]);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        (await Records.FindAsync("order", order)).Value!.ETag.ShouldBe(1);
    }

    [Test]
    public async Task FindExistingAsync_ShouldAnswerOnlyTheRecordsOfTheEntity()
    {
        // Arrange
        var order = await InsertAsync("order");
        var customer = await InsertAsync("customer");

        // Act
        var result = await Links.FindExistingAsync("order", [order, customer]);

        // Assert
        result.Value.ShouldBe([order]);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task EnsureIndexAsync_ShouldIndexTheLink(bool isUnique)
    {
        // Act
        await Links.EnsureIndexAsync("order", "customerId", isUnique);
        var result = await Links.EnsureIndexAsync("order", "customerId", isUnique);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var index = (await IndexesAsync("order")).Single(IsLinkIndex);
        index["key"].AsBsonDocument.Names.ShouldBe(["customerId"]);
        index.GetValue("unique", false).AsBoolean.ShouldBe(isUnique);
    }

    [Test]
    public async Task InsertAsync_ASecondOneToOneLink_ShouldBeRefused()
    {
        // Arrange
        await Links.EnsureIndexAsync("user", "profileId", true);
        var link = new JObject { ["profileId"] = new JObject { ["$uuid"] = Guid.CreateVersion7().ToString("D") } };
        await Records.InsertAsync(NewRequest("user") with { Record = link });
        await Records.InsertAsync(NewRequest("user"));

        // Act
        var result = await Records.InsertAsync(NewRequest("user") with { Record = link });

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<LinkTakenError>();
    }

    [Test]
    public async Task WriteAsync_BothSidesOfAOneToOneSelfLink_ShouldTakeItFromTheFormerHolder()
    {
        // Arrange
        await Links.EnsureIndexAsync("user", "parentId", true);
        var record = await InsertAsync("user");
        var holder = NewRequest("user") with { Record = LinkTo(record) };
        await Records.InsertAsync(holder);
        var changed = NewRequest("user", record) with { ETag = 2, Record = LinkTo(record) };

        // Act
        var result = await Links.WriteAsync(changed, 1, [new InboundLinks("childId", "user", "parentId", [record])]);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var holders = await Links.FindLinkingAsync("user", "parentId", [record]);
        holders.Value.ShouldBe([new LinkHolder(record, record)]);
        (await Records.FindAsync("user", holder.Id)).Value!.ETag.ShouldBeGreaterThan(1);
    }

    private static JObject LinkTo(Guid id) =>
        new() { ["parentId"] = new JObject { ["$uuid"] = id.ToString("D") } };

    private static bool IsLinkIndex(BsonDocument index) => index["name"].AsString.StartsWith("link_");

    private static InboundLinks Orders(params Guid[] ids) => new("orderIds", "order", "customerId", ids);

    private static WriteRecordRequest NewRequest(string entity, Guid? id = null) =>
        new(entity, id ?? Guid.CreateVersion7(), 1, Now, Now, []);

    private async Task<Guid> InsertAsync(string entity)
    {
        var request = NewRequest(entity);
        (await Records.InsertAsync(request)).IsSuccess.ShouldBeTrue();
        return request.Id;
    }

    private async Task<List<BsonDocument>> IndexesAsync(string entity)
    {
        var database = _driver.GetDatabase($"{_tenant.Current!.StorageIdentifier}_data");
        var indexes = await database.GetCollection<BsonDocument>(entity).Indexes.ListAsync();
        return await indexes.ToListAsync();
    }

    private ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ITenantContextResolver>(_tenant);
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