using System.Net;
using Dilcore.Blueprints.Store;
using Dilcore.MongoDB.Abstractions.Keys;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class BlueprintsIndexInitializerTests
{
    private int _createManyCalls;
    private List<string> _indexOrder = null!;

    [Test]
    public async Task EnsureAsync_SameStorageIdentifier_CreatesIndexesOnce()
    {
        var (factory, indexes) = CreateFactory();
        var sut = CreateInitializer();

        var first = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var second = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        VerifyIndexWork(factory, indexes, Times.Once());
    }

    [Test]
    public async Task EnsureAsync_DifferentStorageIdentifiers_CreatesIndexesPerTenant()
    {
        var (factory, indexes) = CreateFactory();
        var sut = CreateInitializer();

        var first = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var second = await sut.EnsureAsync("tenant-b", factory.Object, CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        VerifyIndexWork(factory, indexes, Times.Exactly(2));
    }

    [Test]
    public async Task EnsureAsync_ConcurrentFirstRequests_CreatesIndexesOnce()
    {
        var (factory, indexes) = CreateFactory();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _createManyCalls = 0;
        SetupDelayedCreateMany(indexes, started, release, CountCreateManyCall);

        var sut = CreateInitializer();
        var first = sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var second = sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult();
        var results = await Task.WhenAll(first, second);

        results.Should().OnlyContain(result => result.IsSuccess);
        _createManyCalls.Should().Be(1);
    }

    [Test]
    public async Task EnsureAsync_WhenCreationFails_RetriesOnNextCall()
    {
        var (factory, indexes) = CreateFactory();
        SetupFailThenSucceed(indexes);
        var sut = CreateInitializer();

        var failed = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var retried = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        AssertCreationFailed(failed);
        retried.IsSuccess.Should().BeTrue();
        VerifyIndexWrites(indexes, Times.Exactly(2));
    }

    [Test]
    public async Task EnsureAsync_WhenCreationFails_LogsExceptionAndHidesDetails()
    {
        var (factory, indexes) = CreateFactory();
        var exception = new InvalidOperationException("secret mongo failure");
        SetupCreateManyFailure(indexes, exception);
        var logger = CreateErrorLogger();
        var sut = new BlueprintsIndexInitializer(logger.Object);

        var result = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        AssertCreationFailed(result);
        result.Errors.Should().NotContain(error => error.Message.Contains("secret mongo failure"));
        VerifyErrorLogged(logger, exception);
    }

    [Test]
    public async Task EnsureAsync_WhenLegacyIndexIsMissing_StillCreatesIndexes()
    {
        var (factory, indexes) = CreateFactory();
        indexes
            .Setup(x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()))
            .ThrowsAsync(CreateIndexNotFoundException());

        var sut = CreateInitializer();
        var result = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task EnsureAsync_DropsLegacySchemaNameIndexBeforeCreatingIndexes()
    {
        var (factory, indexes) = CreateFactory();
        _indexOrder = [];
        SetupIndexOrder(indexes);

        var sut = CreateInitializer();
        var result = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _indexOrder.Should().Equal("drop", "create");
    }

    private void SetupIndexOrder(Mock<IMongoIndexManager<EntityDefinitionDocument>> indexes)
    {
        indexes
            .Setup(x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()))
            .Callback(RecordDrop)
            .Returns(Task.CompletedTask);
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .Callback(RecordCreate)
            .ReturnsAsync(["entity_definitions_schema_name"]);
    }

    private void RecordDrop()
    {
        _indexOrder.Add("drop");
    }

    private void RecordCreate()
    {
        _indexOrder.Add("create");
    }

    private void CountCreateManyCall()
    {
        Interlocked.Increment(ref _createManyCalls);
    }

    private static BlueprintsIndexInitializer CreateInitializer()
    {
        return new BlueprintsIndexInitializer(NullLogger<BlueprintsIndexInitializer>.Instance);
    }

    private static MongoCommandException CreateIndexNotFoundException()
    {
        var connectionId = new ConnectionId(new ServerId(new ClusterId(), new DnsEndPoint("localhost", 27017)));
        var command = new BsonDocument("dropIndexes", "entity_definitions");
        var result = new BsonDocument
        {
            ["ok"] = 0,
            ["code"] = 27,
            ["codeName"] = "IndexNotFound",
            ["errmsg"] = "index not found"
        };

        return new MongoCommandException(connectionId, "index not found", command, result);
    }

    private static (Mock<IMongoDbCollectionFactory> Factory, Mock<IMongoIndexManager<EntityDefinitionDocument>> Indexes) CreateFactory()
    {
        var indexes = CreateIndexesMock();
        var collection = new Mock<IMongoCollection<EntityDefinitionDocument>>();
        collection.SetupGet(x => x.Indexes).Returns(indexes.Object);

        var factory = new Mock<IMongoDbCollectionFactory>();
        factory
            .Setup(x => x.GetCollectionAsync<EntityDefinitionDocument>(
                It.IsAny<MongoDocumentBindingKey>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(collection.Object));

        return (factory, indexes);
    }

    private static Mock<IMongoIndexManager<EntityDefinitionDocument>> CreateIndexesMock()
    {
        var indexes = new Mock<IMongoIndexManager<EntityDefinitionDocument>>();
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(["entity_definitions_schema_name"]);
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return indexes;
    }

    private static void VerifyIndexWork(
        Mock<IMongoDbCollectionFactory> factory,
        Mock<IMongoIndexManager<EntityDefinitionDocument>> indexes,
        Times times)
    {
        factory.Verify(
            x => x.GetCollectionAsync<EntityDefinitionDocument>(
                It.IsAny<MongoDocumentBindingKey>(),
                It.IsAny<CancellationToken>()),
            times);
        VerifyIndexWrites(indexes, times);
    }

    private static void VerifyIndexWrites(
        Mock<IMongoIndexManager<EntityDefinitionDocument>> indexes,
        Times times)
    {
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()),
            times);
        indexes.Verify(
            x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()),
            times);
    }

    private static void SetupDelayedCreateMany(
        Mock<IMongoIndexManager<EntityDefinitionDocument>> indexes,
        TaskCompletionSource started,
        TaskCompletionSource release,
        Action onCall)
    {
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .Returns(DelayCreateManyAsync);

        async Task<IEnumerable<string>> DelayCreateManyAsync(IEnumerable<CreateIndexModel<EntityDefinitionDocument>> models, CancellationToken cancellationToken)
        {
            onCall();
            started.TrySetResult();
            await release.Task;
            return ["entity_definitions_schema_name"];
        }
    }

    private static void SetupFailThenSucceed(Mock<IMongoIndexManager<EntityDefinitionDocument>> indexes)
    {
        indexes
            .SetupSequence(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("index creation failed"))
            .ReturnsAsync(["entity_definitions_schema_name"]);
    }

    private static void SetupCreateManyFailure(
        Mock<IMongoIndexManager<EntityDefinitionDocument>> indexes,
        Exception exception)
    {
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
    }

    private static Mock<ILogger<BlueprintsIndexInitializer>> CreateErrorLogger()
    {
        var logger = new Mock<ILogger<BlueprintsIndexInitializer>>();
        logger.Setup(x => x.IsEnabled(LogLevel.Error)).Returns(true);
        return logger;
    }

    private static void AssertCreationFailed(Result result)
    {
        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be("Failed to create Blueprints indexes.");
    }

    private static void VerifyErrorLogged(Mock<ILogger<BlueprintsIndexInitializer>> logger, Exception exception)
    {
        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("tenant-a")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
