using Dilcore.Blueprints.Store.Repositories;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class PendingRelationshipChangeRepositoryTests
{
    private Mock<IGenericRepository<PendingRelationshipChangeDocument>> _documents = null!;
    private PendingRelationshipChangeRepository _sut = null!;

    [OneTimeSetUp]
    public void RegisterGuids() =>
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

    [SetUp]
    public void Setup()
    {
        _documents = new Mock<IGenericRepository<PendingRelationshipChangeDocument>>();
        _sut = new PendingRelationshipChangeRepository(_documents.Object);
    }

    [Test]
    public async Task GetByTenantIdAsync_WhenFound_ReturnsDocumentAndFiltersById()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var document = CreateDocument(tenantId);
        SetupGet(Result.Ok(document));

        // Act
        var result = await _sut.GetByTenantIdAsync(tenantId);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(document);
        ReadSentGuidFilter().ShouldBe(tenantId);
    }

    [Test]
    public async Task GetByTenantIdAsync_WhenNotFound_ReturnsNull()
    {
        // Arrange
        SetupGet(Result.Fail<PendingRelationshipChangeDocument>(new DocumentNotFoundError()));

        // Act
        var result = await _sut.GetByTenantIdAsync(Guid.CreateVersion7());

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Test]
    public async Task GetByTenantIdAsync_WhenReadFails_ReturnsFailure()
    {
        // Arrange
        SetupGet(Result.Fail<PendingRelationshipChangeDocument>("mongo unavailable"));

        // Act
        var result = await _sut.GetByTenantIdAsync(Guid.CreateVersion7());

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("mongo unavailable");
    }

    [Test]
    public async Task StoreAsync_WhenCalled_DelegatesDocumentAndCancellationToken()
    {
        // Arrange
        var document = CreateDocument(Guid.CreateVersion7());
        using var cancellation = new CancellationTokenSource();
        SetupStore(Result.Ok(document));

        // Act
        var result = await _sut.StoreAsync(document, cancellation.Token);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(document);
        _documents.Verify(x => x.StoreAsync(document, cancellation.Token), Times.Once);
    }

    [Test]
    public async Task StoreAsync_WhenWriteFails_ReturnsFailure()
    {
        // Arrange
        var document = CreateDocument(Guid.CreateVersion7());
        SetupStore(Result.Fail<PendingRelationshipChangeDocument>("write failed"));

        // Act
        var result = await _sut.StoreAsync(document);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("write failed");
    }

    [Test]
    public async Task DeleteAsync_WhenDeleted_ReturnsSuccessAndFiltersById()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        SetupDelete(Result.Ok(true));

        // Act
        var result = await _sut.DeleteAsync(tenantId);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        ReadSentGuidFilter().ShouldBe(tenantId);
    }

    [Test]
    public async Task DeleteAsync_WhenNotFound_ReturnsSuccess()
    {
        // Arrange
        SetupDelete(Result.Fail<bool>(new DocumentNotFoundError()));

        // Act
        var result = await _sut.DeleteAsync(Guid.CreateVersion7());

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task DeleteAsync_WhenDeleteFails_ReturnsFailure()
    {
        // Arrange
        SetupDelete(Result.Fail<bool>("delete failed"));

        // Act
        var result = await _sut.DeleteAsync(Guid.CreateVersion7());

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("delete failed");
    }

    private static PendingRelationshipChangeDocument CreateDocument(Guid tenantId)
    {
        return new PendingRelationshipChangeDocument
        {
            Id = tenantId,
            TenantId = tenantId,
            ChangeId = Guid.CreateVersion7(),
            Kind = "AddReference",
            Phase = "Applying",
            SourceEntityId = Guid.CreateVersion7()
        };
    }

    private void SetupGet(Result<PendingRelationshipChangeDocument> result)
    {
        _documents
            .Setup(x => x.GetAsync(
                It.IsAny<FilterDefinition<PendingRelationshipChangeDocument>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    private void SetupStore(Result<PendingRelationshipChangeDocument> result)
    {
        _documents
            .Setup(x => x.StoreAsync(
                It.IsAny<PendingRelationshipChangeDocument>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    private void SetupDelete(Result<bool> result)
    {
        _documents
            .Setup(x => x.DeleteAsync(
                It.IsAny<FilterDefinition<PendingRelationshipChangeDocument>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }

    private Guid ReadSentGuidFilter()
    {
        var filter = (FilterDefinition<PendingRelationshipChangeDocument>)_documents.Invocations.Single().Arguments[0];
        var registry = BsonSerializer.SerializerRegistry;
        var rendered = filter.Render(new(registry.GetSerializer<PendingRelationshipChangeDocument>(), registry));
        return rendered["_id"].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard);
    }
}