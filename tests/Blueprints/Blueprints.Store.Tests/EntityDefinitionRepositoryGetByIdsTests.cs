using Dilcore.Blueprints.Store.Repositories;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MultiTenant.Abstractions;
using MongoDB.Driver;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class EntityDefinitionRepositoryGetByIdsTests
{
    private Mock<IGenericRepository<EntityDefinitionDocument>> _documents = null!;
    private EntityDefinitionRepository _sut = null!;

    [SetUp]
    public void Setup()
    {
        _documents = new Mock<IGenericRepository<EntityDefinitionDocument>>();
        var tenants = new Mock<ITenantContextResolver>();
        _sut = new EntityDefinitionRepository(
            _documents.Object,
            Mock.Of<IMapper>(),
            tenants.Object,
            Mock.Of<IMongoDbCollectionFactory>(),
            new BlueprintsIndexInitializer(NullLogger<BlueprintsIndexInitializer>.Instance));
    }

    [Test]
    public async Task GetByIdsAsync_WhenNoneMatch_ShouldReturnAnEmptyList()
    {
        // Arrange
        SetupList(Result.Ok<IReadOnlyList<EntityDefinitionDocument>>([]));

        // Act
        var result = await _sut.GetByIdsAsync([Guid.CreateVersion7()]);

        // Assert
        result.Value.ShouldBeEmpty();
    }

    [Test]
    public async Task GetByIdsAsync_WhenTheReadFails_ShouldReturnTheFailure()
    {
        // Arrange
        SetupList(Result.Fail<IReadOnlyList<EntityDefinitionDocument>>("unavailable"));

        // Act
        var result = await _sut.GetByIdsAsync([Guid.CreateVersion7()]);

        // Assert
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("unavailable");
    }

    [Test]
    public async Task GetByIdsAsync_ShouldPassTheCancellationTokenOn()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        SetupList(Result.Ok<IReadOnlyList<EntityDefinitionDocument>>([]));

        // Act
        await _sut.GetByIdsAsync([Guid.CreateVersion7()], cancellation.Token);

        // Assert
        _documents.Verify(x => x.GetListAsync(
            It.IsAny<FilterDefinition<EntityDefinitionDocument>>(), cancellation.Token));
    }

    private void SetupList(Result<IReadOnlyList<EntityDefinitionDocument>> result)
    {
        _documents
            .Setup(x => x.GetListAsync(
                It.IsAny<FilterDefinition<EntityDefinitionDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
    }
}