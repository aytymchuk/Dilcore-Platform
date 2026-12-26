using Dilcore.Authentication.Abstractions;
using Dilcore.Identity.Actors.Abstractions;
using Dilcore.Tenancy.Core.Abstractions;
using Dilcore.Tenancy.Core.Features.GetList;
using FluentResults;

namespace Dilcore.Tenancy.Core.Tests.Features.GetList;

/// <summary>
/// Unit tests for GetTenantsListHandler using mocked dependencies.
/// </summary>
[TestFixture]
public class GetTenantsListHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IUserContext> _userContextMock = null!;
    private Mock<ITenantRepository> _tenantRepositoryMock = null!;
    private GetTenantsListHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _userContextMock = new Mock<IUserContext>();
        _tenantRepositoryMock = new Mock<ITenantRepository>();
        _sut = new GetTenantsListHandler(
            _grainFactoryMock.Object,
            _userContextMock.Object,
            _tenantRepositoryMock.Object);
    }

    [Test]
    public async Task Handle_ShouldReturnEmptyList_WhenUserHasNoTenants()
    {
        // Arrange
        SetupUserTenants("test-user-123", []);

        // Act
        var result = await _sut.Handle(new GetTenantsListQuery(), CancellationToken.None);

        // Assert
        result.ShouldBeSuccessWithValue().ShouldBeEmpty();
        _tenantRepositoryMock.Verify(
            x => x.GetBySystemNamesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task Handle_ShouldReturnSingleTenant_WhenUserHasOneTenant()
    {
        // Arrange
        var tenant = CreateTenant("test-tenant", "Test Tenant", "Description", "storage-identifier", "test-user-123");
        SetupUserTenants("test-user-123", ["test-tenant"]);
        SetupRepositoryTenants([tenant]);

        // Act
        var result = await _sut.Handle(new GetTenantsListQuery(), CancellationToken.None);

        // Assert
        var tenants = result.ShouldBeSuccessWithValue();
        tenants.ShouldHaveSingleItem();
        tenants[0].SystemName.ShouldBe("test-tenant");
        tenants[0].Name.ShouldBe("Test Tenant");
    }

    [Test]
    public async Task Handle_ShouldReturnMultipleTenants_WhenUserHasMultipleTenants()
    {
        // Arrange
        SetupUserTenants("test-user-123", ["tenant-one", "tenant-two", "tenant-three"]);
        SetupRepositoryTenants(
        [
            CreateTenant("tenant-one", "Tenant One", "First", "prefix1", "test-user-123"),
            CreateTenant("tenant-two", "Tenant Two", "Second", "prefix2", "test-user-123"),
            CreateTenant("tenant-three", "Tenant Three", "Third", "prefix3", "test-user-123")
        ]);

        // Act
        var result = await _sut.Handle(new GetTenantsListQuery(), CancellationToken.None);

        // Assert
        var retrievedTenants = result.ShouldBeSuccessWithValue();
        retrievedTenants.Count.ShouldBe(3);
        retrievedTenants.Select(GetSystemName)
            .ShouldBe(["tenant-one", "tenant-two", "tenant-three"], ignoreOrder: true);
    }

    [Test]
    public async Task Handle_ShouldReturnFailure_WhenRepositoryFails()
    {
        // Arrange
        SetupUserTenants("test-user-123", ["test-tenant"]);
        var repositoryError = new Error("Repository error");
        _tenantRepositoryMock
            .Setup(x => x.GetBySystemNamesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IReadOnlyList<Tenant>>(repositoryError));

        // Act
        var result = await _sut.Handle(new GetTenantsListQuery(), CancellationToken.None);

        // Assert
        result.ShouldBeFailed();
        result.Errors.ShouldContain(repositoryError);
    }

    [Test]
    public async Task Handle_ShouldMapPropertiesCorrectly_ToTenant()
    {
        // Arrange
        var tenant = CreateTenant("test-tenant", "Test Tenant", "Test Description", "test-storage", "creator-123");
        SetupUserTenants("test-user-123", ["test-tenant"]);
        SetupRepositoryTenants([tenant]);

        // Act
        var result = await _sut.Handle(new GetTenantsListQuery(), CancellationToken.None);

        // Assert
        AssertMappedTenant(result.ShouldBeSuccessWithValue().ShouldHaveSingleItem(), tenant);
    }

    [Test]
    public async Task Handle_ShouldUseUserContextId_ToGetUserGrain()
    {
        // Arrange
        SetupUserTenants("specific-user-id", []);

        // Act
        await _sut.Handle(new GetTenantsListQuery(), CancellationToken.None);

        // Assert
        _grainFactoryMock.Verify(x => x.GetGrain<IUserGrain>("specific-user-id", null), Times.Once);
    }

    private void SetupUserTenants(string userId, string[] tenantIds)
    {
        _userContextMock.Setup(x => x.Id).Returns(userId);
        var userGrainMock = new Mock<IUserGrain>();
        userGrainMock.Setup(x => x.GetTenantsAsync())
            .ReturnsAsync(tenantIds.Select(id => new TenantAccess { TenantId = id }).ToArray());
        _grainFactoryMock.Setup(x => x.GetGrain<IUserGrain>(userId, null)).Returns(userGrainMock.Object);
    }

    private void SetupRepositoryTenants(Tenant[] tenants)
    {
        _tenantRepositoryMock
            .Setup(x => x.GetBySystemNamesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Tenant>>(tenants));
    }

    private static Tenant CreateTenant(
        string systemName,
        string name,
        string description,
        string storageIdentifier,
        string createdById)
    {
        return new Tenant
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            SystemName = systemName,
            Description = description,
            StorageIdentifier = storageIdentifier,
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
    }

    private static void AssertMappedTenant(Tenant actual, Tenant expected)
    {
        actual.Id.ShouldBe(expected.Id);
        actual.Name.ShouldBe(expected.Name);
        actual.SystemName.ShouldBe(expected.SystemName);
        actual.Description.ShouldBe(expected.Description);
        actual.StorageIdentifier.ShouldBe(expected.StorageIdentifier);
        actual.CreatedAt.ShouldBe(expected.CreatedAt);
        actual.CreatedById.ShouldBe(expected.CreatedById);
    }

    private static string GetSystemName(Tenant tenant)
    {
        return tenant.SystemName;
    }
}