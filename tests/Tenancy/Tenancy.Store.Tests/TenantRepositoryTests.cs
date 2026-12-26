using Shouldly;

namespace Dilcore.Tenancy.Store.Tests;

[TestFixture]
public class TenantRepositoryTests
{
    private Mock<IGenericRepository<TenantDocument>>? _genericRepositoryMock;
    private Mock<ILogger<TenantRepository>>? _loggerMock;
    private TenantRepository? _sut;

    [SetUp]
    public void SetUp()
    {
        _genericRepositoryMock = new Mock<IGenericRepository<TenantDocument>>();
        _loggerMock = new Mock<ILogger<TenantRepository>>();
        _sut = new TenantRepository(_genericRepositoryMock.Object, _loggerMock.Object);
    }

    [Test]
    public async Task StoreAsync_ShouldSucceed_WhenRepositorySucceeds()
    {
        // Arrange
        var tenant = CreateTenant("Test Tenant", "test-tenant");
        SetupStoreSuccess(tenant);

        // Act
        var result = await _sut!.StoreAsync(tenant);

        // Assert
        AssertStoredTenant(result, tenant);
    }

    [Test]
    public async Task StoreAsync_ShouldFail_WhenRepositoryFails()
    {
        // Arrange
        var tenant = new Tenant { Name = "Fail", SystemName = "fail", StorageIdentifier = "fail", CreatedById = "test-user" };
        var expectedError = new Error("DB Error");

        _genericRepositoryMock!.Setup(x => x.StoreAsync(It.IsAny<TenantDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<TenantDocument>(expectedError));

        // Act
        var result = await _sut!.StoreAsync(tenant);

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task GetBySystemNameAsync_ShouldReturnTenant_WhenFound()
    {
        // Arrange
        const string systemName = "found-tenant";
        SetupFoundTenant(systemName);

        // Act
        var result = await _sut!.GetBySystemNameAsync(systemName);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBeNull();
        result.Value!.SystemName.ShouldBe(systemName);
    }

    private static Tenant CreateTenant(string name, string systemName)
    {
        return new Tenant
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            SystemName = systemName,
            StorageIdentifier = "storage-identifier",
            CreatedById = "test-user"
        };
    }

    private void SetupStoreSuccess(Tenant tenant)
    {
        _genericRepositoryMock!.Setup(x => x.StoreAsync(It.IsAny<TenantDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(TenantDocument.FromDomain(tenant)));
    }

    private void AssertStoredTenant(FluentResults.Result<Tenant> result, Tenant tenant)
    {
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(tenant.Id);
        result.Value.Name.ShouldBe(tenant.Name);
        result.Value.SystemName.ShouldBe(tenant.SystemName);
        _genericRepositoryMock!.Verify(
            x => x.StoreAsync(It.Is<TenantDocument>(d => d.Id == tenant.Id), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void SetupFoundTenant(string systemName)
    {
        var tenantDoc = new TenantDocument
        {
            Id = Guid.CreateVersion7(),
            SystemName = systemName,
            Name = "Found Tenant",
            StorageIdentifier = "prefix",
            CreatedById = "test-user",
            IsDeleted = false
        };
        _genericRepositoryMock!.Setup(x => x.GetAsync(It.IsAny<FilterDefinition<TenantDocument>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(tenantDoc));
    }

    [Test]
    public async Task GetBySystemNameAsync_ShouldReturnNull_WhenNotFound()
    {
        // Arrange
        var systemName = "missing-tenant";

        _genericRepositoryMock!.Setup(x => x.GetAsync(It.IsAny<FilterDefinition<TenantDocument>>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(Result.Ok<TenantDocument>(null!));

        // Act
        var result = await _sut!.GetBySystemNameAsync(systemName);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }
}