using Dilcore.Blueprints.Store.Repositories;
using Dilcore.MongoDB.Abstractions.Keys;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.MultiTenant.Abstractions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class EntityDefinitionRepositoryGetBySchemaNameTests
{
    private Mock<IGenericRepository<EntityDefinitionDocument>> _documents = null!;
    private Mock<IMapper> _mapper = null!;
    private Mock<ITenantContextResolver> _tenants = null!;
    private Mock<IMongoDbCollectionFactory> _collections = null!;
    private EntityDefinitionRepository _sut = null!;

    [SetUp]
    public void Setup()
    {
        _documents = new Mock<IGenericRepository<EntityDefinitionDocument>>();
        _mapper = new Mock<IMapper>();
        _tenants = new Mock<ITenantContextResolver>();
        _collections = new Mock<IMongoDbCollectionFactory>();
        _sut = new EntityDefinitionRepository(
            _documents.Object,
            _mapper.Object,
            _tenants.Object,
            _collections.Object,
            new BlueprintsIndexInitializer(NullLogger<BlueprintsIndexInitializer>.Instance));
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenFound_ShouldReturnMappedEntity()
    {
        // Arrange
        var document = new EntityDefinitionDocument { SchemaName = "customer", DisplayName = "Customer" };
        var expected = new EntityDefinition { SchemaName = "customer", DisplayName = "Customer" };
        SetupGet(Result.Ok(document));
        _mapper.Setup(x => x.Map<EntityDefinition>(document)).Returns(expected);

        // Act
        var result = await _sut.GetBySchemaNameAsync("CUSTOMER");

        // Assert
        result.Value.ShouldBe(expected);
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenNotFound_ShouldReturnNull()
    {
        // Arrange
        SetupGet(Result.Fail<EntityDefinitionDocument>(new DocumentNotFoundError("entity_definitions")));

        // Act
        var result = await _sut.GetBySchemaNameAsync("missing");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenTheReadFails_ShouldReturnTheFailure()
    {
        // Arrange
        SetupGet(Result.Fail<EntityDefinitionDocument>("unavailable"));

        // Act
        var result = await _sut.GetBySchemaNameAsync("customer");

        // Assert
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("unavailable");
    }

    [Test]
    public async Task GetBySchemaNameAsync_WhenIndexEnsureFails_ShouldReturnTheFailure()
    {
        // Arrange
        SetupTenantStorage("tenant-a");
        SetupFailedCollection("indexes unavailable");

        // Act
        var result = await _sut.GetBySchemaNameAsync("customer");

        // Assert
        result.IsFailed.ShouldBeTrue();
        _documents.Verify(x => x.GetAsync(
            It.IsAny<FilterDefinition<EntityDefinitionDocument>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GetBySchemaNameAsync_ShouldFilterByWholeSchemaNameIgnoringCase()
    {
        // Arrange
        SetupGet(Result.Fail<EntityDefinitionDocument>(new DocumentNotFoundError("entity_definitions")));

        // Act
        await _sut.GetBySchemaNameAsync("customer.v1");

        // Assert
        var regex = RenderSentFilter()[nameof(EntityDefinitionDocument.SchemaName)].AsBsonRegularExpression;
        regex.Pattern.ShouldBe("^customer\\.v1$");
        regex.Options.ShouldBe("i");
    }

    [Test]
    public async Task GetBySchemaNameAsync_ShouldPassTheCancellationTokenOn()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        SetupGet(Result.Fail<EntityDefinitionDocument>(new DocumentNotFoundError("entity_definitions")));

        // Act
        await _sut.GetBySchemaNameAsync("customer", cancellation.Token);

        // Assert
        _documents.Verify(x => x.GetAsync(
            It.IsAny<FilterDefinition<EntityDefinitionDocument>>(), cancellation.Token));
    }

    private BsonDocument RenderSentFilter()
    {
        var filter = (FilterDefinition<EntityDefinitionDocument>)_documents.Invocations.Single().Arguments[0];
        var registry = BsonSerializer.SerializerRegistry;

        return filter.Render(new(registry.GetSerializer<EntityDefinitionDocument>(), registry));
    }

    private void SetupGet(Result<EntityDefinitionDocument> result) =>
        _documents
            .Setup(x => x.GetAsync(
                It.IsAny<FilterDefinition<EntityDefinitionDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private void SetupTenantStorage(string storageIdentifier)
    {
        ITenantContext? tenant = new TenantContext(Guid.CreateVersion7(), "tenant", storageIdentifier);
        _tenants.Setup(x => x.TryResolve(out tenant)).Returns(true);
    }

    private void SetupFailedCollection(string error) =>
        _collections
            .Setup(x => x.GetCollectionAsync<EntityDefinitionDocument>(
                It.IsAny<MongoDocumentBindingKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IMongoCollection<EntityDefinitionDocument>>(error));
}