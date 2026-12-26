using Dilcore.Tenancy.Actors.Abstractions;
using Shouldly;

namespace Dilcore.Tenancy.Actors.Tests;

/// <summary>
/// Integration tests for TenantGrain using Orleans TestCluster.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TenantGrainTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _fixture = new ClusterFixture();

        var userGrain = _fixture.Cluster.GrainFactory.GetGrain<Dilcore.Identity.Actors.Abstractions.IUserGrain>("test-user-id");
        await userGrain.RegisterAsync("test@example.com", "Test", "User");
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _fixture.Dispose();
    }

    [Test]
    public async Task CreateAsync_ShouldCreateTenant_WhenNotExists()
    {
        // Arrange
        var tenantName = $"test-tenant-{Guid.CreateVersion7():N}";
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>(tenantName);
        const string displayName = "Test Tenant";
        const string description = "A test tenant for unit testing";

        // Act
        var result = await grain.CreateAsync(CreateCommand(displayName, description));

        // Assert
        AssertCreatedTenant(result, tenantName, displayName, description);
    }

    [Test]
    public async Task CreateAsync_ShouldReturnExisting_WhenAlreadyCreated()
    {
        // Arrange
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>($"existing-tenant-{Guid.CreateVersion7():N}");

        // Act
        await grain.CreateAsync(CreateCommand("Existing Tenant", "Original description"));
        var secondResult = await grain.CreateAsync(CreateCommand("Different Name", "Different description"));

        // Assert
        secondResult.IsSuccess.ShouldBeFalse();
        secondResult.ErrorMessage.ShouldNotBeNull();
        secondResult.ErrorMessage.ShouldContain("already exists");
    }

    [Test]
    public async Task GetAsync_ShouldReturnNull_WhenTenantNotExists()
    {
        // Arrange
        var tenantName = $"nonexistent-{Guid.CreateVersion7():N}";
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>(tenantName);

        // Act
        var result = await grain.GetAsync();

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public async Task GetAsync_ShouldReturnTenant_WhenExists()
    {
        // Arrange
        var tenantName = $"get-tenant-{Guid.CreateVersion7():N}";
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>(tenantName);
        const string displayName = "Get Tenant";
        const string description = "Tenant for get test";

        // Act
        await grain.CreateAsync(CreateCommand(displayName, description));
        var result = await grain.GetAsync();

        // Assert
        AssertLoadedTenant(result, tenantName, displayName, description);
    }

    [Test]
    public async Task TenantState_ShouldPersist_AcrossGrainCalls()
    {
        // Arrange
        var tenantName = $"persist-tenant-{Guid.CreateVersion7():N}";
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>(tenantName);
        const string displayName = "Persist Tenant";

        // Act
        await grain.CreateAsync(CreateCommand(displayName, "Tenant for persistence test"));
        var result = await Cluster.GrainFactory.GetGrain<ITenantGrain>(tenantName).GetAsync();

        // Assert
        result.ShouldNotBeNull();
        result.Name.ShouldBe(displayName);
    }

    private static CreateTenantGrainCommand CreateCommand(string displayName, string description)
    {
        return new CreateTenantGrainCommand { DisplayName = displayName, Description = description };
    }

    private static void AssertCreatedTenant(
        TenantCreationResult result,
        string tenantName,
        string displayName,
        string description)
    {
        result.IsSuccess.ShouldBeTrue();
        result.Tenant.ShouldNotBeNull();
        AssertTenantIdentity(result.Tenant, tenantName, displayName, description);
        result.Tenant.StorageIdentifier.ShouldNotBeNullOrEmpty();
        result.Tenant.StorageIdentifier.ShouldStartWith("test");
        result.Tenant.StorageIdentifier.ShouldContain("-");
        result.Tenant.CreatedAt.ShouldBeGreaterThan(DateTime.MinValue);
        result.Tenant.CreatedById.ShouldBe("test-user-id");
    }

    private static void AssertLoadedTenant(
        TenantDto? result,
        string tenantName,
        string displayName,
        string description)
    {
        result.ShouldNotBeNull();
        AssertTenantIdentity(result, tenantName, displayName, description);
        result.CreatedById.ShouldBe("test-user-id");
    }

    private static void AssertTenantIdentity(TenantDto tenant, string tenantName, string displayName, string description)
    {
        tenant.Name.ShouldBe(displayName);
        tenant.SystemName.ShouldBe(tenantName);
        tenant.Description.ShouldBe(description);
    }

    [Test]
    public async Task CreateAsync_ShouldThrow_WhenDisplayNameIsNonAlphanumeric()
    {
        // Arrange
        var tenantName = $"invalid-name-tenant-{Guid.CreateVersion7():N}";
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>(tenantName);
        const string displayName = "!!!";
        const string description = "Tenant with non-alphanumeric name";

        // Act & Assert
        Task CreateInvalidTenantAsync()
        {
            return grain.CreateAsync(CreateCommand(displayName, description));
        }

        var exception = await Should.ThrowAsync<ArgumentException>(CreateInvalidTenantAsync);

        exception.Message.ShouldContain("must contain at least one alphanumeric character");
    }
}