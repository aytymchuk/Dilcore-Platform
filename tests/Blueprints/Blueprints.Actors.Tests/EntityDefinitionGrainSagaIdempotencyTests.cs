using Dilcore.Tests.Common.Fixtures;
using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.RelationshipSagaTestHelpers;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainSagaIdempotencyTests
{
    private BlueprintsClusterFixture<BlueprintStoreConfigurator> _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new BlueprintsClusterFixture<BlueprintStoreConfigurator>();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task ApplyAddReferenceAsync_CalledTwice_ShouldNotDuplicateSide()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, _) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");
        var (_, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        var reference = BuildReference(customerId, "customer", "buyer", "paidOrders", true, "Buyer", "Who pays");

        // Act
        var first = await order.ApplyAddReferenceAsync(reference);
        var second = await order.ApplyAddReferenceAsync(reference);

        // Assert
        first.IsSuccess.ShouldBeTrue(first.ErrorMessage);
        second.IsSuccess.ShouldBeTrue(second.ErrorMessage);
        (await NamesInAsync(order)).ShouldBe(["buyer"]);
    }

    [Test]
    public async Task ApplyUpdateReferenceAsync_CalledTwice_ShouldBeNoOp()
    {
        // Arrange
        var (order, customerId) = await CreateOrderWithCustomerIdAsync();
        var initial = BuildReference(customerId, "customer", "buyer", "paidOrders", true, "Buyer", "Who pays");
        var updated = initial with { Name = "Payer", Description = "Pays bills" };
        await order.ApplyAddReferenceAsync(initial);

        // Act
        var first = await order.ApplyUpdateReferenceAsync(updated);
        var second = await order.ApplyUpdateReferenceAsync(updated);

        // Assert
        AssertUnchangedReplay(first, second);
        var side = await SideInAsync(order, "buyer");
        side.Name.ShouldBe("Payer");
        side.Description.ShouldBe("Pays bills");
    }

    [Test]
    public async Task ApplyRemoveReferenceAsync_CalledTwice_ShouldSucceedBothTimes()
    {
        // Arrange
        var (order, customerId) = await CreateOrderWithCustomerIdAsync();
        await order.ApplyAddReferenceAsync(BuildReference(customerId, "customer", "buyer", "paidOrders", true, "Buyer"));

        // Act
        var first = await order.ApplyRemoveReferenceAsync("buyer", keepNameFree: false);
        var second = await order.ApplyRemoveReferenceAsync("buyer", keepNameFree: false);

        // Assert
        first.IsSuccess.ShouldBeTrue(first.ErrorMessage);
        second.IsSuccess.ShouldBeTrue(second.ErrorMessage);
        (await NamesInAsync(order)).ShouldBeEmpty();
        (await order.GetAsync())!.RetiredReferenceSchemaNames.ShouldContain("buyer");
    }

    [Test]
    public async Task ApplyCreateEntityAsync_CalledTwice_ShouldBeNoOp()
    {
        // Arrange
        var orderId = Guid.CreateVersion7();
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster, orderId, Guid.CreateVersion7());
        var planned = CreatePlannedOrder(orderId);

        // Act
        var first = await order.ApplyCreateEntityAsync(planned);
        var second = await order.ApplyCreateEntityAsync(planned);

        // Assert
        first.IsSuccess.ShouldBeTrue(first.ErrorMessage);
        second.IsSuccess.ShouldBeTrue(second.ErrorMessage);
        second.Entity!.ETag.ShouldBe(first.Entity!.ETag);
    }

    [Test]
    public async Task ApplyRollbackCreateAsync_CalledTwice_ShouldSucceedBothTimes()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, _) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");

        // Act
        var first = await order.ApplyRollbackCreateAsync();
        var second = await order.ApplyRollbackCreateAsync();

        // Assert
        first.IsSuccess.ShouldBeTrue(first.ErrorMessage);
        second.IsSuccess.ShouldBeTrue(second.ErrorMessage);
        (await order.GetAsync()).ShouldBeNull();
    }

    [Test]
    public async Task RestoreReferenceAsync_CalledTwice_ShouldBeNoOp()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, _) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");
        var (_, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        var reference = BuildReference(customerId, "customer", "buyer", "paidOrders", true, "Buyer", "Who pays");
        await order.ApplyAddReferenceAsync(reference);
        await order.ApplyRemoveReferenceAsync("buyer", keepNameFree: false);

        // Act
        var first = await order.RestoreReferenceAsync(reference, freeRetiredName: true);
        var second = await order.RestoreReferenceAsync(reference, freeRetiredName: true);

        // Assert
        AssertUnchangedReplay(first, second);
        (await NamesInAsync(order)).ShouldBe(["buyer"]);
        (await order.GetAsync())!.RetiredReferenceSchemaNames.ShouldNotContain("buyer");
    }

    [Test]
    public async Task ApplyAddReferenceAsync_WhenExistingAndIncomingHaveNullReverseSchemaName_ShouldReturnSchemaNameTaken()
    {
        // Arrange
        var (order, customerId) = await CreateOrderWithCustomerIdAsync();
        var existing = BuildReference(customerId, "customer", "buyer", "paidOrders", true) with { ReverseSchemaName = null, RelationshipId = null };
        var incoming = BuildReference(customerId, "customer", "buyer", "paidOrders", true) with { ReverseSchemaName = null, RelationshipId = null };
        await order.ApplyAddReferenceAsync(existing);

        // Act
        var result = await order.ApplyAddReferenceAsync(incoming);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.SchemaNameTakenCode);
    }

    private static void AssertUnchangedReplay(EntityDefinitionGrainResult first, EntityDefinitionGrainResult second)
    {
        first.IsSuccess.ShouldBeTrue(first.ErrorMessage);
        second.IsSuccess.ShouldBeTrue(second.ErrorMessage);
        second.Entity!.ETag.ShouldBe(first.Entity!.ETag);
        second.Entity.UpdatedAt.ShouldBe(first.Entity.UpdatedAt);
    }

    private async Task<(IEntityDefinitionGrain Order, Guid CustomerId)> CreateOrderWithCustomerIdAsync()
    {
        var tenantId = Guid.CreateVersion7();
        var (order, _) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");
        var (_, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        return (order, customerId);
    }

    private static PlannedEntityDefinitionGrainDto CreatePlannedOrder(Guid orderId) => new()
    {
        Id = orderId,
        SchemaName = "order",
        DisplayName = "Order",
        Description = "Customer order",
        CreatedAtUtc = DateTime.UtcNow
    };
}