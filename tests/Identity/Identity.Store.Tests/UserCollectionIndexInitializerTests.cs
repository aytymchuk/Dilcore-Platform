using System.Net;
using Dilcore.Identity.Store;
using Dilcore.Identity.Store.Entities;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using FluentAssertions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using Moq;

namespace Dilcore.Identity.Store.Tests;

[TestFixture]
public class UserCollectionIndexInitializerTests
{
    [Test]
    public async Task StartAsync_DropsLegacyIndexesBeforeCreatingReplacementIndexes()
    {
        var (sut, indexes) = CreateInitializer();
        var order = new List<string>();
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((name, _) => order.Add($"drop:{name}"))
            .Returns(Task.CompletedTask);
        indexes
            .Setup(x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<UserDocument>>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("create"))
            .ReturnsAsync(["users_identity_id", "users_email"]);

        await sut.StartAsync(CancellationToken.None);

        order.Should().Equal("drop:identityId_1", "drop:email_1", "create");
    }

    [Test]
    public async Task StartAsync_WhenLegacyIndexIsMissing_StillCreatesIndexes()
    {
        var (sut, indexes) = CreateInitializer();
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(CreateIndexNotFoundException());

        var start = async () => await sut.StartAsync(CancellationToken.None);

        await start.Should().NotThrowAsync();
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<UserDocument>>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task StartAsync_WhenDropFailsForOtherReasons_PropagatesTheError()
    {
        var (sut, indexes) = CreateInitializer();
        indexes
            .Setup(x => x.DropOneAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("drop failed"));

        var start = async () => await sut.StartAsync(CancellationToken.None);

        await start.Should().ThrowAsync<InvalidOperationException>().WithMessage("drop failed");
        indexes.Verify(
            x => x.CreateManyAsync(
                It.IsAny<IEnumerable<CreateIndexModel<UserDocument>>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static (UserCollectionIndexInitializer Initializer, Mock<IMongoIndexManager<UserDocument>> Indexes) CreateInitializer()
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

        var collection = new Mock<IMongoCollection<UserDocument>>();
        collection.SetupGet(x => x.Indexes).Returns(indexes.Object);

        var factory = new Mock<IMongoDbCollectionFactory>();
        factory
            .Setup(x => x.GetCollectionAsync<UserDocument>(
                It.IsAny<MongoDocumentBindingKey>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(collection.Object));

        var services = new ServiceCollection();
        services.AddSingleton(factory.Object);
        var provider = services.BuildServiceProvider();
        var sut = new UserCollectionIndexInitializer(provider.GetRequiredService<IServiceScopeFactory>());

        return (sut, indexes);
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
}
