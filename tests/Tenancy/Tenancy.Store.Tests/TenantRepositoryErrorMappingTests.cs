using Dilcore.MongoDB.Abstractions.Results;
using Shouldly;

namespace Dilcore.Tenancy.Store.Tests;

[TestFixture]
public class TenantRepositoryErrorMappingTests
{
    private Mock<IGenericRepository<TenantDocument>> _genericRepository = null!;
    private TenantRepository _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _genericRepository = new Mock<IGenericRepository<TenantDocument>>();
        _sut = new TenantRepository(_genericRepository.Object, Mock.Of<ILogger<TenantRepository>>());
    }

    [Test]
    public async Task GetBySystemNameAsync_WhenDocumentIsMissing_ReturnsNull()
    {
        // Act
        _genericRepository
            .Setup(x => x.GetAsync(It.IsAny<FilterDefinition<TenantDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<TenantDocument>(new DocumentNotFoundError()));

        var result = await _sut.GetBySystemNameAsync("missing");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Test]
    public async Task StoreAsync_WhenRepositoryFails_ReturnsFailure()
    {
        // Arrange
        var tenant = new Tenant
        {
            Name = "Fail",
            SystemName = "fail",
            StorageIdentifier = "fail",
            CreatedById = "test-user"
        };
        _genericRepository
            .Setup(x => x.StoreAsync(It.IsAny<TenantDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<TenantDocument>(new Error("DB Error")));

        // Act
        var result = await _sut.StoreAsync(tenant);

        // Assert
        result.IsFailed.ShouldBeTrue();
    }
}