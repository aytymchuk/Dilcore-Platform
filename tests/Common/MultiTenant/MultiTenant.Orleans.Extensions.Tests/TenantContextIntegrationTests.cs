using Dilcore.MultiTenant.Orleans.Extensions.Tests.TestGrains;
using Orleans.TestingHost;
using Shouldly;

namespace Dilcore.MultiTenant.Orleans.Extensions.Tests;

/// <summary>
/// Integration tests for tenant context propagation through Orleans grain calls.
/// </summary>
[TestFixture]
public class TenantContextIntegrationTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _fixture = new ClusterFixture();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        Cluster.StopAllSilos();
        Cluster.Dispose();
        _fixture.Dispose();
    }

    [SetUp]
    public void SetUp()
    {
        // Clear RequestContext before each test
        RequestContext.Clear();
    }

    [Test]
    public async Task Grain_ShouldReceiveTenantContext_WhenSetInRequestContext()
    {
        // Arrange
        var grain = CreateGrain();
        var tenantId = Guid.CreateVersion7();
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "test-tenant", "storage-123"));
        var tenantName = await grain.GetCurrentTenantNameAsync();
        var storageId = await grain.GetCurrentTenantStorageIdentifierAsync();

        // Act
        var resolvedTenantId = await grain.GetCurrentTenantIdAsync();

        // Assert
        tenantName.ShouldBe("test-tenant");
        storageId.ShouldBe("storage-123");
        resolvedTenantId.ShouldBe(tenantId);
    }

    private ITenantTestGrain CreateGrain()
    {
        return Cluster.GrainFactory.GetGrain<ITenantTestGrain>(Guid.CreateVersion7().ToString());
    }

    [Test]
    public async Task Grain_ShouldReceiveNull_WhenNoTenantContextSet()
    {
        // Arrange
        var grainId = Guid.CreateVersion7().ToString();
        var grain = Cluster.GrainFactory.GetGrain<ITenantTestGrain>(grainId);

        // Act
        var tenantName = await grain.GetCurrentTenantNameAsync();
        var tenantId = await grain.GetCurrentTenantIdAsync();

        // Assert
        tenantName.ShouldBeNull();
        tenantId.ShouldBe(Guid.Empty);
    }

    [Test]
    public async Task TenantContext_ShouldPropagateAcrossGrainCalls()
    {
        // Arrange
        var grainId1 = Guid.CreateVersion7().ToString();
        var grainId2 = Guid.CreateVersion7().ToString();
        var grain1 = Cluster.GrainFactory.GetGrain<ITenantTestGrain>(grainId1);

        var tenantId = Guid.CreateVersion7();
        // Set tenant context in RequestContext
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(tenantId, "propagated-tenant", "prop-storage-456"));

        // Act - grain1 calls grain2 and gets its tenant name
        var tenantNameFromGrain2 = await grain1.CallAnotherGrainAndGetTenantNameAsync(grainId2);

        // Assert - grain2 should see the same tenant context
        tenantNameFromGrain2.ShouldBe("propagated-tenant");
    }

    [Test]
    public async Task TenantContext_ShouldIsolateAcrossDifferentCalls()
    {
        // Arrange
        var grain = CreateGrain();
        var tenantNameA = await ReadTenantNameAsync(grain, "tenant-a", "storage-a");
        RequestContext.Clear();

        // Act
        var tenantNameB = await ReadTenantNameAsync(grain, "tenant-b", "storage-b");

        // Assert
        tenantNameA.ShouldBe("tenant-a");
        tenantNameB.ShouldBe("tenant-b");
        tenantNameB.ShouldNotBe(tenantNameA);
    }

    private static async Task<string?> ReadTenantNameAsync(ITenantTestGrain grain, string name, string storage)
    {
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(Guid.CreateVersion7(), name, storage));
        return await grain.GetCurrentTenantNameAsync();
    }

    [Test]
    public async Task TenantContext_WithOnlyName_ShouldPropagate()
    {
        // Arrange
        var grainId = Guid.CreateVersion7().ToString();
        var grain = Cluster.GrainFactory.GetGrain<ITenantTestGrain>(grainId);

        // Set tenant context with only name
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(Guid.CreateVersion7(), "name-only-tenant", null));

        // Act
        var tenantName = await grain.GetCurrentTenantNameAsync();
        var storageId = await grain.GetCurrentTenantStorageIdentifierAsync();

        // Assert
        tenantName.ShouldBe("name-only-tenant");
        storageId.ShouldBeNull();
    }

    [Test]
    public async Task TenantContext_WithOnlyStorageIdentifier_ShouldPropagate()
    {
        // Arrange
        var grainId = Guid.CreateVersion7().ToString();
        var grain = Cluster.GrainFactory.GetGrain<ITenantTestGrain>(grainId);

        // Set tenant context with only storage identifier
        OrleansTenantContextAccessor.SetTenantContext(
            new TenantContext(Guid.CreateVersion7(), null, "storage-only-789"));

        // Act
        var tenantName = await grain.GetCurrentTenantNameAsync();
        var storageId = await grain.GetCurrentTenantStorageIdentifierAsync();

        // Assert
        tenantName.ShouldBeNull();
        storageId.ShouldBe("storage-only-789");
    }
}