using Orleans.TestingHost;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainTenantIsolationTests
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
        _fixture.Dispose();
    }

    [Test]
    public async Task GetAsync_ShouldKeepIndependentState_WhenSameEntityIdUsesDifferentTenants()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var tenantA = Guid.CreateVersion7();
        var tenantB = Guid.CreateVersion7();
        var grainA = EntityDefinitionGrainSetup.GetGrain(Cluster, entityId, tenantA);
        var grainB = EntityDefinitionGrainSetup.GetGrain(Cluster, entityId, tenantB);

        // Act
        await grainA.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Tenant A Entity"));
        var missing = await grainB.GetAsync();
        var owner = await grainA.GetAsync();

        // Assert
        missing.ShouldBeNull();
        owner.ShouldNotBeNull();
        owner!.DisplayName.ShouldBe("Tenant A Entity");
    }

    [Test]
    public async Task GetAsync_ShouldKeepOwnerAvailable_WhenOtherTenantLooksUpFirst()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var tenantA = Guid.CreateVersion7();
        var tenantB = Guid.CreateVersion7();
        var grainA = EntityDefinitionGrainSetup.GetGrain(Cluster, entityId, tenantA);
        var grainB = EntityDefinitionGrainSetup.GetGrain(Cluster, entityId, tenantB);

        // Act
        await grainA.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Tenant A Entity"));
        var otherTenant = await grainB.GetAsync();
        var owner = await grainA.GetAsync();

        // Assert
        otherTenant.ShouldBeNull();
        owner.ShouldNotBeNull();
        owner!.DisplayName.ShouldBe("Tenant A Entity");
    }
}