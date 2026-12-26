using System.Net;
using Dilcore.Identity.Store;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;

namespace Dilcore.Identity.Store.Tests;

[TestFixture]
public class UserCollectionIndexInitializerTests
{
    [Test]
    public async Task StartAsync_DropsLegacyIndexesBeforeCreatingReplacementIndexes()
    {
        // Arrange
        var (sut, indexes) = CreateInitializer();
        var order = new List<string>();
        SetupIndexOrderTracking(indexes, order);

        // Act
        await sut.StartAsync(CancellationToken.None);

        // Assert
        order.ShouldBe(["drop:identityId_1", "drop:email_1", "create"]);
    }

    [Test]
    public async Task StartAsync_WhenLegacyIndexIsMissing_StillCreatesIndexes()
    {
        // Arrange
        var (sut, indexes) = CreateInitializer();
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(CreateIndexNotFoundException());

        // Act
        await StartShouldNotThrowAsync(sut);

        // Assert
        VerifyIndexesCreated(indexes, Times.Once());
    }

    [Test]
    public async Task StartAsync_WhenDropFailsForOtherReasons_PropagatesTheError()
    {
        // Arrange
        var (sut, indexes) = CreateInitializer();
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("drop failed"));

        // Act
        await StartShouldThrowDropFailedAsync(sut);

        // Assert
        VerifyIndexesCreated(indexes, Times.Never());
    }

    private static (UserCollectionIndexInitializer Initializer, Mock<IMongoIndexManager<UserDocument>> Indexes) CreateInitializer()
    {
        var indexes = CreateIndexesMock();
        var collection = new Mock<IMongoCollection<UserDocument>>();
        collection.SetupGet(x => x.Indexes).Returns(indexes.Object);
        var sut = new UserCollectionIndexInitializer(CreateScopeFactory(collection.Object));
        return (sut, indexes);
    }

    private static Mock<IMongoIndexManager<UserDocument>> CreateIndexesMock()
    {
        var indexes = new Mock<IMongoIndexManager<UserDocument>>();
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<UserDocument>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(["users_identity_id", "users_email"]);
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return indexes;
    }

    private static IServiceScopeFactory CreateScopeFactory(IMongoCollection<UserDocument> collection)
    {
        var factory = new Mock<IMongoDbCollectionFactory>();
        factory
            .Setup(x => x.GetCollectionAsync<UserDocument>(
                It.IsAny<MongoDocumentBindingKey>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(collection));
        var services = new ServiceCollection();
        services.AddSingleton(factory.Object);
        return services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
    }

    private static MongoCommandException CreateIndexNotFoundException()
    {
        var connectionId = new ConnectionId(new ServerId(new ClusterId(), new DnsEndPoint("localhost", 27017)));
        var command = new BsonDocument("dropIndexes", "users");
        var result = new BsonDocument
        {
            ["ok"] = 0,
            ["code"] = 27,
            ["codeName"] = "IndexNotFound",
            ["errmsg"] = "index not found"
        };

        return new MongoCommandException(connectionId, "index not found", command, result);
    }

    private static void SetupIndexOrderTracking(
        Mock<IMongoIndexManager<UserDocument>> indexes,
        List<string> order)
    {
        void RecordDrop(string name, CancellationToken _)
        {
            order.Add($"drop:{name}");
        }

        void RecordCreate()
        {
            order.Add("create");
        }

        SetupDropTracking(indexes, RecordDrop);
        SetupCreateTracking(indexes, RecordCreate);
    }

    private static void SetupDropTracking(
        Mock<IMongoIndexManager<UserDocument>> indexes,
        Action<string, CancellationToken> recordDrop)
    {
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(recordDrop)
            .Returns(Task.CompletedTask);
    }

    private static void SetupCreateTracking(
        Mock<IMongoIndexManager<UserDocument>> indexes,
        Action recordCreate)
    {
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<UserDocument>>>(),
                It.IsAny<CancellationToken>()))
            .Callback(recordCreate)
            .ReturnsAsync(["users_identity_id", "users_email"]);
    }

    private static async Task StartShouldNotThrowAsync(UserCollectionIndexInitializer sut)
    {
        Task StartAsync()
        {
            return sut.StartAsync(CancellationToken.None);
        }

        Func<Task> start = StartAsync;
        await Should.NotThrowAsync(start);
    }

    private static async Task StartShouldThrowDropFailedAsync(UserCollectionIndexInitializer sut)
    {
        Task StartAsync()
        {
            return sut.StartAsync(CancellationToken.None);
        }

        Func<Task> start = StartAsync;
        var exception = await Should.ThrowAsync<InvalidOperationException>(start);
        exception.Message.ShouldBe("drop failed");
    }

    private static void VerifyIndexesCreated(Mock<IMongoIndexManager<UserDocument>> indexes, Times times)
    {
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<UserDocument>>>(),
                It.IsAny<CancellationToken>()),
            times);
    }
}