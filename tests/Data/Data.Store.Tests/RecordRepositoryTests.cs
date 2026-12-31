using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using Dilcore.Data.Domain;
using Dilcore.Data.Store.Repositories;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using Moq;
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
        result.Value.Id.ShouldBe(request.Id);
        capture.Token.ShouldBe(cts.Token);
        capture.Document!["_id"].ShouldBe(new BsonBinaryData(request.Id, GuidRepresentation.Standard));
    }

    [Test]
    public async Task InsertAsync_DateTimeWithOffset_ReturnsTheStoredUtcValue()
    {
        // Arrange
        var sut = CreateRepositoryWithInsertCapture(new InsertCapture());
        var request = CreateSampleInsertRequest() with
        {
            DataJson = """{"at":"2026-05-01T12:00:00.1234567+02:00"}""",
            Fields = [new RecordFieldSchema("at", RecordFieldType.DateTime)]
        };

        // Act
        var result = await sut.InsertAsync(request);

        // Assert
        result.Value.DataJson.ShouldBe("""{"at":"2026-05-01T10:00:00.123Z"}""");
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
    public async Task GetByIdAsync_ExistingDocument_ReturnsStoredRecordAndForwardsCancellationToken()
    {
        // Arrange
        var request = CreateSampleInsertRequest();
        var doc = BuildStoredDoc(request);
        using var cts = new CancellationTokenSource();
        var capture = new FindCapture();
        var sut = CreateRepository(SetupCollectionFactory(SetupCollectionWithDocs([doc], capture).Object));

        // Act
        var result = await sut.GetByIdAsync("customer", request.Id, cts.Token);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value!.Id.ShouldBe(request.Id);
        capture.Token.ShouldBe(cts.Token);
    }

    [Test]
    public async Task GetByIdAsync_MissingDocument_ReturnsNull()
    {
        // Arrange
        var collection = SetupCollectionWithDocs([], new FindCapture());
        var sut = CreateRepository(SetupCollectionFactory(collection.Object));

        // Act
        var result = await sut.GetByIdAsync("customer", Guid.CreateVersion7());

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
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

    private static RecordRepository CreateRepository(Mock<IMongoDbCollectionFactory> factory) =>
        new(factory.Object, NullLogger<RecordRepository>.Instance);

    private static RecordRepository CreateRepositoryWithInsertCapture(InsertCapture capture)
    {
        var collection = new Mock<IMongoCollection<BsonDocument>>();
        collection
            .Setup(x => x.InsertOneAsync(It.IsAny<BsonDocument>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<BsonDocument, InsertOneOptions, CancellationToken>(capture.Record)
            .Returns(Task.CompletedTask);
        return CreateRepository(SetupCollectionFactory(collection.Object));
    }

    private static BsonDocument BuildStoredDoc(InsertRecordRequest request) =>
        RecordBsonConverter.ToBsonDocument(
            request.Id, request.ETag, request.CreatedAt, request.UpdatedAt, request.DataJson, request.Fields);

    private static InsertRecordRequest CreateSampleInsertRequest()
    {
        var now = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);
        return new InsertRecordRequest(
            "customer",
            Guid.CreateVersion7(),
            1L,
            now,
            now,
            "{\"name\":\"Acme\"}",
            [new RecordFieldSchema("name", RecordFieldType.String)]);
    }

    private static Mock<IMongoDbCollectionFactory> SetupCollectionFactory(IMongoCollection<BsonDocument> collection)
    {
        var factory = new Mock<IMongoDbCollectionFactory>();
        factory
            .Setup(x => x.GetCollectionAsync(
                new MongoDatabaseKey(MongoDbExtensions.DatabaseName),
                "customer",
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
                "customer",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IMongoCollection<BsonDocument>>(failureMessage));
        return factory;
    }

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