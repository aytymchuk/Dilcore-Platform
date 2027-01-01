using Dilcore.Blueprints.Domain;
using Dilcore.Tests.Common.Fixtures;
using Orleans.Runtime;
using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.RelationshipSagaTestHelpers;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityRelationshipGrainRecoveryTests
{
    private BlueprintsClusterFixture<FailingStoreConfigurator> _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new BlueprintsClusterFixture<FailingStoreConfigurator>();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [SetUp]
    public void SetUp()
    {
        FailingWrites.Reset();
        PendingStoreSpy.Reset();
    }

    [Test]
    public async Task AddAsync_WhenSecondSaveAndUndoFail_ShouldRecoverViaReminder()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        PendingStoreSpy.HoldClear(tenantId);
        FailSourceThenTargetUndo(orderId, customerId);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);
        AssertRollingBackAndRelease(tenantId);
        await WaitUntilPendingClearedAsync(tenantId);

        // Assert
        (await NamesInAsync(order)).ShouldBeEmpty();
        (await NamesInAsync(customer)).ShouldBeEmpty();

        Task ActAsync() => Gate(Cluster, tenantId).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    [Test]
    public async Task UpdateAsync_WhenSecondSaveAndUndoFail_ShouldRecoverViaReminder()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        var command = UpdateBuyer(await ETagAsync(order));
        PendingStoreSpy.HoldClear(tenantId);
        FailSourceThenTargetUndo(orderId, customerId);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);
        AssertRollingBackAndRelease(tenantId);
        await WaitUntilPendingClearedAsync(tenantId);

        // Assert
        await AssertOriginalTextsAsync(order, customer);

        Task ActAsync() => Gate(Cluster, tenantId).UpdateAsync(orderId, command);
    }

    [Test]
    public async Task RemoveAsync_WhenSecondSaveAndUndoFail_ShouldRecoverViaReminder()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        PendingStoreSpy.HoldClear(tenantId);
        FailSourceThenTargetUndo(orderId, customerId);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);
        AssertRollingBackAndRelease(tenantId);
        await WaitUntilPendingClearedAsync(tenantId);

        // Assert
        (await NamesInAsync(order)).ShouldBe(["buyerId"]);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds"]);

        Task ActAsync() => Gate(Cluster, tenantId).RemoveAsync(orderId, new RemoveEntityReferenceGrainCommand { SchemaName = "buyerId" });
    }

    [Test]
    public async Task CreateEntityAsync_WhenSourceSaveAndUndoFail_ShouldRecoverViaReminder()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (customer, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        var orderId = Guid.CreateVersion7();
        PendingStoreSpy.HoldClear(tenantId);
        FailSourceThenTargetUndo(orderId, customerId);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);
        AssertRollingBackAndRelease(tenantId);
        await WaitUntilPendingClearedAsync(tenantId);

        // Assert
        (await EntityDefinitionGrainSetup.GetGrain(Cluster, orderId, tenantId).GetAsync()).ShouldBeNull();
        (await NamesInAsync(customer)).ShouldBeEmpty();

        Task ActAsync() => Gate(Cluster, tenantId).CreateEntityAsync(orderId, OrderWithBuyerCommand(customerId));
    }

    [Test]
    public async Task AddAsync_WhenSecondSaveAndUndoFail_ShouldRecoverViaDrainPendingAsync()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        var gate = Gate(Cluster, tenantId);
        PendingStoreSpy.HoldClear(tenantId);
        FailSourceThenTargetUndo(orderId, customerId);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);
        AssertRollingBackAndRelease(tenantId);
        await gate.DrainPendingAsync();

        // Assert
        await AssertClearedAndEmptyAsync(tenantId, order, customer);

        Task ActAsync() => gate.AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    [Test]
    public async Task DrainPendingAsync_WithSeededApplyingAdd_ShouldCompleteSecondSideWithoutDuplicates()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, _, customer, _) = await SeedHalfAppliedAddAsync(Cluster, tenantId);

        // Act
        await Gate(Cluster, tenantId).DrainPendingAsync();

        // Assert
        (await NamesInAsync(order)).ShouldBe(["buyerId"]);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds"]);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task DrainPendingAsync_WithSeededApplyingAddAndSecondStepFailing_ShouldRollbackFirstSide()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, _) = await SeedHalfAppliedAddAsync(Cluster, tenantId);
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Gate(Cluster, tenantId).DrainPendingAsync();

        // Assert
        (await NamesInAsync(order)).ShouldBeEmpty();
        (await NamesInAsync(customer)).ShouldBeEmpty();
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task AddAsync_WhenPendingAddExists_ShouldDrainPendingBeforeApplyingNewChange()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await SeedHalfAppliedAddAsync(Cluster, tenantId);

        // Act
        var result = await Gate(Cluster, tenantId).AddAsync(orderId, Add(customerId, "Customer", "secondId"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await NamesInAsync(order)).ShouldBe(["buyerId", "secondId"]);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds", "orderIds"]);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task DrainPendingAsync_WhenTargetDeletedBeforeSecondStep_ShouldRollbackFirstSideAndClearPending()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var missingOrderId = Guid.CreateVersion7();
        var (customer, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        var relationshipId = Guid.CreateVersion7();
        var forward = BuildReference(customerId, "customer", "buyerId", "paidOrderIds", true, "Buyer", null, relationshipId);
        var reverse = BuildReference(missingOrderId, "order", "paidOrderIds", "buyerId", false, "Paid orders", null, relationshipId);
        await customer.ApplyAddReferenceAsync(reverse);
        PendingStoreSpy.Seed(tenantId, BuildApplyingAdd(tenantId, missingOrderId, customerId, forward, reverse));

        // Act
        await Gate(Cluster, tenantId).DrainPendingAsync();

        // Assert
        (await NamesInAsync(customer)).ShouldBeEmpty();
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task DrainPendingAsync_WhenSourceAtMaxReferences_ShouldRollbackFirstSideAndClearPending()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        await FillReferencesAsync(order, customerId, EntityDefinitionLimits.MaxReferencesPerEntity);
        var relationshipId = Guid.CreateVersion7();
        var forward = BuildReference(customerId, "customer", "overflow", "revOverflow", true, "Overflow", null, relationshipId);
        var reverse = BuildReference(orderId, "order", "revOverflow", "overflow", false, "Rev overflow", null, relationshipId);
        await customer.ApplyAddReferenceAsync(reverse);
        PendingStoreSpy.Seed(tenantId, BuildApplyingAdd(tenantId, orderId, customerId, forward, reverse));

        // Act
        await Gate(Cluster, tenantId).DrainPendingAsync();

        // Assert
        (await NamesInAsync(customer)).ShouldBeEmpty();
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task UpdateAsync_WhenMidRenameSaveFails_ShouldRestoreOriginalNameAndAllowRetry()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, _) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        var gate = Gate(Cluster, tenantId);
        var command = UpdateBuyer(await ETagAsync(order));
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);
        var retry = await gate.UpdateAsync(orderId, command);

        // Assert
        retry.IsSuccess.ShouldBeTrue(retry.ErrorMessage);
        await AssertUpdatedTextsAsync(order, customer);

        Task ActAsync() => gate.UpdateAsync(orderId, command);
    }

    [Test]
    public async Task RestoreReferenceAsync_WhenAnotherSideHoldsName_ShouldRefuseDuplicateName()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, _) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");
        var (_, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        await order.ApplyAddReferenceAsync(BuildReference(customerId, "customer", "existing", "rev1", true, "Buyer"));
        var conflicting = BuildReference(customerId, "customer", "removed", "rev2", true, "buyer");

        // Act
        var result = await order.RestoreReferenceAsync(conflicting, freeRetiredName: true);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        (await NamesInAsync(order)).ShouldBe(["existing"]);
    }

    [Test]
    public async Task SelfReference_AddUpdateRemove_ShouldWorkCleanly()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (node, nodeId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Node");
        var gate = Gate(Cluster, tenantId);

        // Act
        var added = await gate.AddAsync(nodeId, Add(nodeId, "Node", "parentId") with { Name = "Parent" });
        var updated = await gate.UpdateAsync(nodeId, Update(await ETagAsync(node), "parentId") with { Name = "Root" });
        var removed = await gate.RemoveAsync(nodeId, new RemoveEntityReferenceGrainCommand { SchemaName = "parentId" });

        // Assert
        added.IsSuccess.ShouldBeTrue(added.ErrorMessage);
        updated.IsSuccess.ShouldBeTrue(updated.ErrorMessage);
        removed.IsSuccess.ShouldBeTrue(removed.ErrorMessage);
        (await NamesInAsync(node)).ShouldBeEmpty();
    }

    [Test]
    public async Task CreateEntityAsync_WithoutExternalReferences_ShouldCreateCleanly()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var itemId = Guid.CreateVersion7();
        var item = EntityDefinitionGrainSetup.GetGrain(Cluster, itemId, tenantId);
        var command = EntityDefinitionGrainCommands.Create(displayName: "Item");

        // Act
        var result = await Gate(Cluster, tenantId).CreateEntityAsync(itemId, command);

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await item.GetAsync()).ShouldNotBeNull();
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task ApplyRollbackCreateAsync_WhenClearFailsOnce_ShouldClearEntityOnRetry()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");
        FailingWrites.FailNextClear(orderId);

        // Act
        await Should.ThrowAsync<OrleansException>(RollbackAsync);
        var retry = await RollbackAsync();

        // Assert
        retry.IsSuccess.ShouldBeTrue(retry.ErrorMessage);
        (await order.GetAsync()).ShouldBeNull();

        Task<EntityDefinitionGrainResult> RollbackAsync() => order.ApplyRollbackCreateAsync();
    }

    [Test]
    public async Task AddAsync_WhenPendingClearFailsOnce_ShouldRetryAndSucceed()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        var gate = Gate(Cluster, tenantId);
        PendingStoreSpy.FailNextClear(tenantId);

        // Act
        var result = await gate.AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
        (await NamesInAsync(order)).ShouldBe(["buyerId"]);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds"]);
    }

    [Test]
    public async Task AddAsync_WhenPendingClearExhaustsRetries_ShouldKeepPendingUntilNextDrain()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        var gate = Gate(Cluster, tenantId);
        PendingStoreSpy.HoldClear(tenantId);
        PendingStoreSpy.FailNextClear(tenantId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(AddBuyerAsync);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldNotBeNull();
        PendingStoreSpy.ReleaseClear(tenantId);
        await gate.DrainPendingAsync();

        // Assert
        await AssertLinkedBuyerClearedAsync(tenantId, order, customer);

        Task AddBuyerAsync() => gate.AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    [Test]
    public async Task AddAsync_WhenTransitionToRollbackWriteFailsOnce_ShouldRetryTransitionAndRollback()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        FailingWrites.FailNext(orderId, 4);
        FailingWrites.OnWrite(orderId, FailTransitionWrite);

        // Act
        await Should.ThrowAsync<OrleansException>(AddBuyerAsync);

        // Assert
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
        (await NamesInAsync(order)).ShouldBeEmpty();
        (await NamesInAsync(customer)).ShouldBeEmpty();

        void FailTransitionWrite() => PendingStoreSpy.FailNextWrite(tenantId);
        Task AddBuyerAsync() => Gate(Cluster, tenantId).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    [Test]
    public async Task EntityDefinitionGrain_DirectCrossEntityOperations_ShouldThrow()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, _, customerId) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        var newOrder = EntityDefinitionGrainSetup.GetGrain(Cluster, Guid.CreateVersion7(), tenantId);
        var eTag = await ETagAsync(order);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(CreateCrossEntityAsync);
        await Should.ThrowAsync<InvalidOperationException>(AddCrossEntityAsync);
        await Should.ThrowAsync<InvalidOperationException>(UpdateCrossEntityAsync);
        await Should.ThrowAsync<InvalidOperationException>(RemoveCrossEntityAsync);

        Task CreateCrossEntityAsync() => newOrder.CreateAsync(OrderWithBuyerCommand(customerId));
        Task AddCrossEntityAsync() => order.AddReferenceAsync(Add(customerId, "Customer", "other"));
        Task UpdateCrossEntityAsync() => order.UpdateReferenceAsync(UpdateBuyer(eTag));
        Task RemoveCrossEntityAsync() => order.RemoveReferenceAsync(new RemoveEntityReferenceGrainCommand { SchemaName = "buyerId" });
    }

    [Test]
    public async Task AddAsync_WhenInitialPendingWriteFails_ShouldNotApplyAbortedChangeOnNextDrain()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        var gate = Gate(Cluster, tenantId);
        PendingStoreSpy.FailNextWrite(tenantId);

        // Act
        await Should.ThrowAsync<OrleansException>(AddBuyerAsync);
        await gate.DrainPendingAsync();

        // Assert
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
        (await NamesInAsync(order)).ShouldBeEmpty();
        (await NamesInAsync(customer)).ShouldBeEmpty();

        Task AddBuyerAsync() => gate.AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    private static void AssertRollingBackAndRelease(Guid tenantId)
    {
        PendingStoreSpy.GetSnapshot(tenantId)!.Phase.ShouldBe(PendingChangePhase.RollingBack);
        PendingStoreSpy.ReleaseClear(tenantId);
    }

    private static async Task AssertLinkedBuyerClearedAsync(
        Guid tenantId, IEntityDefinitionGrain order, IEntityDefinitionGrain customer)
    {
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
        (await NamesInAsync(order)).ShouldBe(["buyerId"]);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds"]);
    }

    private static async Task AssertClearedAndEmptyAsync(
        Guid tenantId, IEntityDefinitionGrain order, IEntityDefinitionGrain customer)
    {
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
        (await NamesInAsync(order)).ShouldBeEmpty();
        (await NamesInAsync(customer)).ShouldBeEmpty();
    }

    private static Task WaitUntilPendingClearedAsync(Guid tenantId)
    {
        return WaitUntilAsync(IsClearedAsync);

        Task<bool> IsClearedAsync() => Task.FromResult(PendingStoreSpy.GetSnapshot(tenantId) is null);
    }
}