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

    [Test]
    public async Task UpdateAsync_WithCurrentETag_ChangesNameAndDescriptionOnly()
    {
        // Arrange
        var (grain, created) = await CreateTenantAsync("update");

        // Act
        var result = await grain.UpdateAsync(UpdateCommand("New name", null, created.ETag));

        // Assert
        result.Status.ShouldBe(TenantUpdateStatus.Updated);
        AssertOnlyTextsChanged(result.Tenant.ShouldNotBeNull(), created);
        (await grain.GetAsync()).ShouldBe(result.Tenant);
    }

    [Test]
    public async Task UpdateAsync_Twice_UsesTheNewETag()
    {
        // Arrange
        var (grain, created) = await CreateTenantAsync("update-twice");
        var first = await grain.UpdateAsync(UpdateCommand("First name", null, created.ETag));

        // Act
        var second = await grain.UpdateAsync(UpdateCommand("Second name", null, first.Tenant!.ETag));

        // Assert
        second.Status.ShouldBe(TenantUpdateStatus.Updated);
    }

    [Test]
    public async Task UpdateAsync_WithOutdatedETag_KeepsTheTenant()
    {
        // Arrange
        var (grain, created) = await CreateTenantAsync("outdated");
        await grain.UpdateAsync(UpdateCommand("First name", null, created.ETag));

        // Act
        var result = await grain.UpdateAsync(UpdateCommand("Second name", null, created.ETag));

        // Assert
        result.Status.ShouldBe(TenantUpdateStatus.Outdated);
        (await grain.GetAsync())!.Name.ShouldBe("First name");
    }

    [Test]
    public async Task UpdateAsync_WhenStorageChangedElsewhere_IsOutdatedAndReloads()
    {
        // Arrange
        var (grain, created) = await CreateTenantAsync("changed-elsewhere");
        TenantStoreConfigurator.Repository.ChangeBehindTheGrain(created.SystemName, "Changed elsewhere");

        // Act
        var result = await grain.UpdateAsync(UpdateCommand("Mine", null, created.ETag));

        // Assert
        result.Status.ShouldBe(TenantUpdateStatus.Outdated);
        (await grain.GetAsync())!.Name.ShouldBe("Changed elsewhere");
    }

    [Test]
    public async Task UpdateAsync_WhenTenantNotExists_IsNotFound()
    {
        // Arrange
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>($"missing-{Guid.CreateVersion7():N}");

        // Act
        var result = await grain.UpdateAsync(UpdateCommand("New name", null, 1));

        // Assert
        result.Status.ShouldBe(TenantUpdateStatus.NotFound);
    }

    private async Task<(ITenantGrain Grain, TenantDto Tenant)> CreateTenantAsync(string prefix)
    {
        var grain = Cluster.GrainFactory.GetGrain<ITenantGrain>($"{prefix}-{Guid.CreateVersion7():N}");
        var created = await grain.CreateAsync(CreateCommand("Original name", "Original description"));

        return (grain, created.Tenant!);
    }

    private static UpdateTenantGrainCommand UpdateCommand(string displayName, string? description, long eTag) =>
        new() { DisplayName = displayName, Description = description, ETag = eTag };

    private static void AssertOnlyTextsChanged(TenantDto updated, TenantDto created)
    {
        updated.Name.ShouldBe("New name");
        updated.Description.ShouldBeNull();
        updated.SystemName.ShouldBe(created.SystemName);
        updated.StorageIdentifier.ShouldBe(created.StorageIdentifier);
        updated.CreatedAt.ShouldBe(created.CreatedAt);
        updated.ETag.ShouldNotBe(created.ETag);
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