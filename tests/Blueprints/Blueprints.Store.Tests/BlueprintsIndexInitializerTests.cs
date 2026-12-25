using System.Net;
using Dilcore.Blueprints.Store;
using Dilcore.Blueprints.Store.Entities;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using FluentAssertions;
using FluentResults;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using Moq;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class BlueprintsIndexInitializerTests
{
    [Test]
    public async Task EnsureAsync_SameStorageIdentifier_CreatesIndexesOnce()
    {
        var (factory, indexes) = CreateFactory();
        var sut = CreateInitializer();

        var first = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var second = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        factory.Verify(
            x => x.GetCollectionAsync<EntityDefinitionDocument>(
                It.IsAny<MongoDocumentBindingKey>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        indexes.Verify(
            x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()),
            Times.Once);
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
        factory.Verify(
            x => x.GetCollectionAsync<EntityDefinitionDocument>(
                It.IsAny<MongoDocumentBindingKey>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        indexes.Verify(
            x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Test]
    public async Task EnsureAsync_ConcurrentFirstRequests_CreatesIndexesOnce()
    {
        var (factory, indexes) = CreateFactory();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;

        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .Returns(async (IEnumerable<CreateIndexModel<EntityDefinitionDocument>> _, CancellationToken _) =>
            {
                Interlocked.Increment(ref calls);
                started.TrySetResult();
                await release.Task;
                return ["entity_definitions_schema_name"];
            });

        var sut = CreateInitializer();
        var first = sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var second = sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        release.TrySetResult();

        var results = await Task.WhenAll(first, second);

        results.Should().OnlyContain(result => result.IsSuccess);
        calls.Should().Be(1);
    }

    [Test]
    public async Task EnsureAsync_WhenCreationFails_RetriesOnNextCall()
    {
        var (factory, indexes) = CreateFactory();
        indexes
            .SetupSequence(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("index creation failed"))
            .ReturnsAsync(["entity_definitions_schema_name"]);

        var sut = CreateInitializer();

        var failed = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);
        var retried = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        failed.IsFailed.Should().BeTrue();
        failed.Errors.Should().ContainSingle()
            .Which.Message.Should().Be("Failed to create Blueprints indexes.");
        retried.IsSuccess.Should().BeTrue();
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        indexes.Verify(
            x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Test]
    public async Task EnsureAsync_WhenCreationFails_LogsExceptionAndHidesDetails()
    {
        var (factory, indexes) = CreateFactory();
        var exception = new InvalidOperationException("secret mongo failure");
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);

        var logger = new Mock<ILogger<BlueprintsIndexInitializer>>();
        logger.Setup(x => x.IsEnabled(LogLevel.Error)).Returns(true);
        var sut = new BlueprintsIndexInitializer(logger.Object);

        var result = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        result.IsFailed.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Message.Should().Be("Failed to create Blueprints indexes.");
        result.Errors.Should().NotContain(error => error.Message.Contains("secret mongo failure"));
        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("tenant-a")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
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
        var order = new List<string>();
        indexes
            .Setup(x => x.DropOneAsync("schemaName_1", It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("drop"))
            .Returns(Task.CompletedTask);
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("create"))
            .ReturnsAsync(["entity_definitions_schema_name"]);

        var sut = CreateInitializer();
        var result = await sut.EnsureAsync("tenant-a", factory.Object, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Should().Equal("drop", "create");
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
        var indexes = new Mock<IMongoIndexManager<EntityDefinitionDocument>>();
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<EntityDefinitionDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(["entity_definitions_schema_name"]);
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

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
}
