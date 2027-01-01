using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Store.Repositories;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Json;
using Dilcore.MongoDB.Extensions;
using Dilcore.MongoDB.NewtonsoftJson;
using Dilcore.MongoDB.Abstractions.Keys;
using Dilcore.MongoDB.DependencyInjection;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using Moq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Shouldly;

namespace Dilcore.Data.Store.Tests;

[TestFixture]
public class RecordRepositoryTests
{
    [Test]
    public async Task InsertAsync_ValidRecord_InsertsBsonDocumentWithForwardedCancellationToken()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var capture = new InsertCapture();
        var sut = CreateRepositoryWithInsertCapture(capture);
        var request = CreateSampleInsertRequest();

        // Act
        var result = await sut.InsertAsync(request, cts.Token);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        capture.Token.ShouldBe(cts.Token);
        capture.Document!["_id"].ShouldBe(new BsonBinaryData(request.Id, GuidRepresentation.Standard));
        capture.Document["eTag"].BsonType.ShouldBe(BsonType.Int64);
    }

    [Test]
    public async Task InsertAsync_ExtendedJsonValues_AreStoredWithTheirTypes()
    {
        // Arrange
        var capture = new InsertCapture();
        var sut = CreateRepositoryWithInsertCapture(capture);
        var request = CreateSampleInsertRequest() with { Record = Read(TypedJson) };

        // Act
        var result = await sut.InsertAsync(request);

        // Assert
        result.Value["id"]!.Value<string>().ShouldBe(request.Id.ToString("D"));
        capture.Document!.Contains("id").ShouldBeFalse();
        capture.Document.Contains("data").ShouldBeFalse();
        AssertTypes(capture.Document!);
    }

    [Test]
    public async Task InsertAsync_DuplicateKey_ReturnsSanitizedConflictErrorWithoutTenantPrefix()
    {
        // Arrange
        var collection = new Mock<IMongoCollection<BsonDocument>>();
        collection
            .Setup(x => x.InsertOneAsync(It.IsAny<BsonDocument>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(CreateDuplicateKeyException("E11000 duplicate key error collection: acme-1234_data.customer"));
        var sut = CreateRepository(SetupCollectionFactory(collection.Object));

        // Act
        var result = await sut.InsertAsync(CreateSampleInsertRequest());

        // Assert
        var conflict = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>();
        conflict.Message.ShouldNotContain("acme-1234");
        conflict.Message.ShouldNotContain("_data");
    }

    [Test]
    public async Task InsertAsync_CollectionResolutionFailsWithSensitiveNames_ReturnsSanitizedUnexpectedError()
    {
        // Arrange
        var factory = SetupFailingCollectionFactory("Failed resolving acme-1234_data.customer");
        var sut = CreateRepository(factory);

        // Act
        var result = await sut.InsertAsync(CreateSampleInsertRequest());

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<UnexpectedError>();
        error.Message.ShouldNotContain("acme-1234");
        error.Message.ShouldNotContain("_data");
    }

    [Test]
    public async Task FindAsync_CollectionResolutionFailsWithSensitiveNames_ReturnsSanitizedUnexpectedError()
    {
        // Arrange
        var factory = SetupFailingCollectionFactory("Failed resolving acme-1234_data.customer");
        var sut = CreateRepository(factory);

        // Act
        var result = await sut.FindAsync("customer", Guid.CreateVersion7());

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<UnexpectedError>();
        error.Message.ShouldNotContain("acme-1234");
        error.Message.ShouldNotContain("_data");
    }

    [Test]
    public async Task UpdateAsync_CollectionResolutionFailsWithSensitiveNames_ReturnsSanitizedUnexpectedError()
    {
        // Arrange
        var factory = SetupFailingCollectionFactory("Failed resolving acme-1234_data.customer");
        var sut = CreateRepository(factory);

        // Act
        var result = await sut.UpdateAsync(CreateSampleInsertRequest() with { ETag = 2 }, 1);

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<UnexpectedError>();
        error.Message.ShouldNotContain("acme-1234");
        error.Message.ShouldNotContain("_data");
    }

    [Test]
    public async Task DeleteAsync_CollectionResolutionFailsWithSensitiveNames_ReturnsSanitizedUnexpectedError()
    {
        // Arrange
        var factory = SetupFailingCollectionFactory("Failed resolving acme-1234_data.customer");
        var sut = CreateRepository(factory);

        // Act
        var result = await sut.DeleteAsync("customer", Guid.CreateVersion7(), 1);

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<UnexpectedError>();
        error.Message.ShouldNotContain("acme-1234");
        error.Message.ShouldNotContain("_data");
    }

    [Test]
    public async Task DeleteAsync_ClaimReleaseFailsAfterTheRecordIsDeleted_ReturnsSanitizedUnexpectedError()
    {
        // Arrange
        var records = SetupCollectionThatDeletes();
        var factory = SetupCollectionFactory(records.Object);
        FailToResolve(factory, DataStorageNames.RecordIdsCollectionName, "Failed resolving acme-1234_data._recordIds");
        var sut = CreateRepository(factory);

        // Act
        var result = await sut.DeleteAsync("customer", Guid.CreateVersion7(), 1);

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<UnexpectedError>();
        error.Message.ShouldNotContain("acme-1234");
        records.Verify(
            x => x.DeleteOneAsync(It.IsAny<FilterDefinition<BsonDocument>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task HasAnyAsync_EvaluatesWhetherCollectionHasAtLeastOneDocument(bool hasDocument)
    {
        // Arrange
        var docs = hasDocument ? new[] { new BsonDocument("_id", 1) } : Array.Empty<BsonDocument>();
        using var cts = new CancellationTokenSource();
        var capture = new FindCapture();
        var sut = CreateRepository(SetupCollectionFactory(SetupCollectionWithDocs(docs, capture).Object));

        // Act
        var result = await sut.HasAnyAsync("customer", cts.Token);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(hasDocument);
        capture.Token.ShouldBe(cts.Token);
    }

    private const string TypedJson = """
        {"total":{"$numberDecimal":"5"},"at":{"$date":"2026-05-01T10:00:00.123Z"},
         "owner":{"$uuid":"01950000-0000-7000-8000-000000000001"},"note":"2026-05-01T10:00:00Z",
         "items":[{"price":{"$numberDecimal":"1.50"}}]}
        """;

    private static JObject Read(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    private static void AssertTypes(BsonDocument data)
    {
        data["total"].BsonType.ShouldBe(BsonType.Decimal128);
        data["at"].BsonType.ShouldBe(BsonType.DateTime);
        data["owner"].AsBsonBinaryData.SubType.ShouldBe(BsonBinarySubType.UuidStandard);
        data["note"].BsonType.ShouldBe(BsonType.String);
        data["items"][0]["price"].BsonType.ShouldBe(BsonType.Decimal128);
    }

    private static RecordRepository CreateRepository(Mock<IMongoDbCollectionFactory> factory) =>
        new(factory.Object, CreateConverter(), NullLogger<RecordRepository>.Instance);

    private static IBsonJsonConverter CreateConverter()
    {
        var services = new ServiceCollection();
        services.AddMongoDb(AddDatabase);
        services.AddNewtonsoftJsonDocuments();
        return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<IBsonJsonConverter>();
    }

    private static void AddDatabase(IMongoDbBuilder builder) =>
        builder.AddCluster("test", UseLocalhost).AddDatabase("test", OnTestCluster);

    private static void UseLocalhost(IMongoClusterBuilder cluster) => cluster.UseConnectionString("mongodb://localhost");

    private static void OnTestCluster(IMongoDatabaseBuilder database) => database.OnCluster("test");

    private static RecordRepository CreateRepositoryWithInsertCapture(InsertCapture capture)
    {
        var collection = new Mock<IMongoCollection<BsonDocument>>();
        collection
            .Setup(x => x.InsertOneAsync(It.IsAny<BsonDocument>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<BsonDocument, InsertOneOptions, CancellationToken>(capture.Record)
            .Returns(Task.CompletedTask);
        return CreateRepository(SetupCollectionFactory(collection.Object));
    }

    private static WriteRecordRequest CreateSampleInsertRequest()
    {
        var now = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);
        return new WriteRecordRequest(
            "customer",
            Guid.CreateVersion7(),
            1L,
            now,
            now,
            Read("""{"name":"Acme"}"""));
    }

    private static Mock<IMongoDbCollectionFactory> SetupCollectionFactory(IMongoCollection<BsonDocument> collection)
    {
        var factory = new Mock<IMongoDbCollectionFactory>();
        factory
            .Setup(x => x.GetCollectionAsync(
                new MongoDatabaseKey(MongoDbExtensions.DatabaseName),
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(collection));
        return factory;
    }

    private static Mock<IMongoDbCollectionFactory> SetupFailingCollectionFactory(string failureMessage)
    {
        var factory = new Mock<IMongoDbCollectionFactory>();
        factory
            .Setup(x => x.GetCollectionAsync(
                new MongoDatabaseKey(MongoDbExtensions.DatabaseName),
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IMongoCollection<BsonDocument>>(failureMessage));
        return factory;
    }

    private static Mock<IMongoCollection<BsonDocument>> SetupCollectionThatDeletes()
    {
        var collection = new Mock<IMongoCollection<BsonDocument>>();
        collection
            .Setup(x => x.DeleteOneAsync(It.IsAny<FilterDefinition<BsonDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteResult.Acknowledged(1));
        return collection;
    }

    private static void FailToResolve(Mock<IMongoDbCollectionFactory> factory, string collection, string message) =>
        factory
            .Setup(x => x.GetCollectionAsync(
                new MongoDatabaseKey(MongoDbExtensions.DatabaseName),
                collection,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IMongoCollection<BsonDocument>>(message));

    private static Mock<IMongoCollection<BsonDocument>> SetupCollectionWithDocs(
        BsonDocument[] docs,
        FindCapture capture)
    {
        var cursor = new Mock<IAsyncCursor<BsonDocument>>();
        cursor.SetupSequence(x => x.MoveNextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(docs.Length > 0)
            .ReturnsAsync(false);
        cursor.SetupGet(x => x.Current).Returns(docs);

        var collection = new Mock<IMongoCollection<BsonDocument>>();
        collection
            .Setup(x => x.FindAsync(
                It.IsAny<FilterDefinition<BsonDocument>>(),
                It.IsAny<FindOptions<BsonDocument, BsonDocument>>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<BsonDocument>, FindOptions<BsonDocument, BsonDocument>, CancellationToken>(capture.Record)
            .ReturnsAsync(cursor.Object);
        return collection;
    }

    private static MongoWriteException CreateDuplicateKeyException(string rawMessage)
    {
        var connectionId = new ConnectionId(new ServerId(new ClusterId(1), new DnsEndPoint("localhost", 27017)));
        var writeError = (WriteError)RuntimeHelpers.GetUninitializedObject(typeof(WriteError));
        SetPrivateField(writeError, "_category", ServerErrorCategory.DuplicateKey);
        SetPrivateField(writeError, "_code", 11000);
        SetPrivateField(writeError, "_message", rawMessage);
        return new MongoWriteException(connectionId, writeError, null, null);
    }

    private static void SetPrivateField(object target, string fieldName, object value) =>
        target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
}