using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.Results.Abstractions;
using Dilcore.Tenancy.Core.Abstractions;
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

    [Test]
    public async Task StoreAsync_WhenTheDocumentChangedMeanwhile_ReturnsConflict()
    {
        // Arrange
        _genericRepository
            .Setup(x => x.StoreAsync(It.IsAny<TenantDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<TenantDocument>(new ConcurrencyConflictError()));

        // Act
        var result = await _sut.StoreAsync(StaleTenant());

        // Assert
        result.HasError<ConflictError>().ShouldBeTrue();
    }

    [Test]
    public async Task StoreAsync_WhenStorageIdentifierDuplicates_ReturnsDuplicateStorageIdentifierError()
    {
        // Arrange
        var error = new DuplicateKeyError("E11000 duplicate key error index: Tenancy.tenants.$tenants_storage_identifier");
        _genericRepository
            .Setup(x => x.StoreAsync(It.IsAny<TenantDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<TenantDocument>(error));

        // Act
        var result = await _sut.StoreAsync(StaleTenant());

        // Assert
        result.HasError<DuplicateStorageIdentifierError>().ShouldBeTrue();
    }

    [Test]
    public async Task StoreAsync_WhenSystemNameDuplicates_DoesNotReturnDuplicateStorageIdentifierError()
    {
        // Arrange
        var error = new DuplicateKeyError("E11000 duplicate key error index: Tenancy.tenants.$tenants_system_name");
        _genericRepository
            .Setup(x => x.StoreAsync(It.IsAny<TenantDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<TenantDocument>(error));

        // Act
        var result = await _sut.StoreAsync(StaleTenant());

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.HasError<DuplicateStorageIdentifierError>().ShouldBeFalse();
        result.HasError<DuplicateKeyError>().ShouldBeTrue();
    }

    private static Tenant StaleTenant() => new()
    {
        Name = "Stale",
        SystemName = "stale",
        StorageIdentifier = "stale",
        CreatedById = "test-user",
        ETag = 5
    };
}