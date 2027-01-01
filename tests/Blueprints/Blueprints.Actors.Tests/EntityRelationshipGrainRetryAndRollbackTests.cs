using Dilcore.Tests.Common.Fixtures;
using Orleans.Runtime;
using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.RelationshipSagaTestHelpers;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityRelationshipGrainRetryAndRollbackTests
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

    [TestCase(2)]
    [TestCase(3)]
    public async Task AddAsync_WhenSecondSaveFailsWithinRetries_ShouldCompleteBothSides(int failures)
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Order");
        var (customer, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        FailingWrites.ResetAttempts(orderId);
        FailingWrites.FailNext(orderId, failures);

        // Act
        var result = await Gate(Cluster, tenantId).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        FailingWrites.WriteAttempts(orderId).ShouldBe(failures + 1);
        (await NamesInAsync(order)).ShouldBe(["buyerId"]);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds"]);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task AddAsync_WhenSecondSaveFailsFourTimes_ShouldRollbackAndNotRetireNames()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, customerId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        FailingWrites.ResetAttempts(orderId);
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(AddBuyerAsync);
        var retry = await AddBuyerAsync();

        // Assert
        FailingWrites.WriteAttempts(orderId).ShouldBe(5);
        retry.IsSuccess.ShouldBeTrue(retry.ErrorMessage);
        await AssertPairAsync(tenantId, order, customer, ["buyerId"], ["paidOrderIds"]);

        Task<EntityDefinitionGrainResult> AddBuyerAsync() =>
            Gate(Cluster, tenantId).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    [Test]
    public async Task UpdateAsync_WhenSecondSaveFailsTwice_ShouldCompleteBothSides()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, _) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        FailingWrites.ResetAttempts(orderId);
        FailingWrites.FailNext(orderId, 2);

        // Act
        var result = await Gate(Cluster, tenantId).UpdateAsync(orderId, UpdateBuyer(await ETagAsync(order)));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        FailingWrites.WriteAttempts(orderId).ShouldBe(3);
        await AssertUpdatedTextsAsync(order, customer);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task UpdateAsync_WhenSecondSaveFailsFourTimes_ShouldRestoreOriginalTexts()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, _) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        var command = UpdateBuyer(await ETagAsync(order));
        FailingWrites.ResetAttempts(orderId);
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        FailingWrites.WriteAttempts(orderId).ShouldBe(4);
        await AssertOriginalTextsAsync(order, customer);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();

        Task ActAsync() => Gate(Cluster, tenantId).UpdateAsync(orderId, command);
    }

    [Test]
    public async Task RemoveAsync_WhenSecondSaveFailsThreeTimes_ShouldRemoveBothSides()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, customer, _) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        FailingWrites.ResetAttempts(orderId);
        FailingWrites.FailNext(orderId, 3);

        // Act
        var result = await Gate(Cluster, tenantId).RemoveAsync(orderId, RemoveBuyerCommand());

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        FailingWrites.WriteAttempts(orderId).ShouldBe(4);
        await AssertPairAsync(tenantId, order, customer, [], []);
    }

    [Test]
    public async Task RemoveAsync_WhenSecondSaveFailsFourTimes_ShouldRestoreAndFreeRestoredName()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (_, orderId, customer, customerId) = await CreateLinkedOrderAndCustomerAsync(Cluster, tenantId);
        var gate = Gate(Cluster, tenantId);
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(RemoveBuyerAsync);
        var reuse = await gate.AddAsync(
            orderId, Add(customerId, "Customer", "secondId") with { RequestedReverseSchemaName = "paidOrderIds" });

        // Assert: the name is taken by the side that was restored, and is not retired.
        reuse.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedSchemaNameTakenCode);
        (await NamesInAsync(customer)).ShouldBe(["paidOrderIds"]);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();

        Task RemoveBuyerAsync() => gate.RemoveAsync(orderId, RemoveBuyerCommand());
    }

    [Test]
    public async Task CreateEntityAsync_WhenSourceSaveFailsTwice_ShouldCreateEntityAndReverseSide()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (customer, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        var orderId = Guid.CreateVersion7();
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster, orderId, tenantId);
        FailingWrites.FailNext(orderId, 2);

        // Act
        var result = await Gate(Cluster, tenantId).CreateEntityAsync(orderId, OrderWithBuyerCommand(customerId));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        FailingWrites.WriteAttempts(orderId).ShouldBe(3);
        (await order.GetAsync()).ShouldNotBeNull();
        (await NamesInAsync(customer)).ShouldBe(["orderIds"]);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }

    [Test]
    public async Task CreateEntityAsync_WhenSourceSaveFailsFourTimes_ShouldRollbackAndNotRetireNames()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (customer, customerId) = await CreateEntityInTenantAsync(Cluster, tenantId, "Customer");
        var orderId = Guid.CreateVersion7();
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(CreateAsync);
        var retry = await CreateAsync();

        // Assert
        retry.IsSuccess.ShouldBeTrue(retry.ErrorMessage);
        retry.Entity.ShouldNotBeNull();
        (await NamesInAsync(customer)).ShouldBe(["orderIds"]);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();

        Task<EntityDefinitionGrainResult> CreateAsync() => Gate(Cluster, tenantId).CreateEntityAsync(orderId, OrderWithBuyerCommand(customerId));
    }

    [Test]
    public async Task CreateEntityAsync_WithTwoReferencesWhenSecondTargetFailsFourTimes_ShouldRollbackFirst()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, product, productId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        var linkId = Guid.CreateVersion7();
        FailingWrites.FailNext(productId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(CreateLinkAsync);

        // Assert
        (await EntityDefinitionGrainSetup.GetGrain(Cluster, linkId, tenantId).GetAsync()).ShouldBeNull();
        await AssertPairAsync(tenantId, order, product, [], []);

        Task CreateLinkAsync() => Gate(Cluster, tenantId).CreateEntityAsync(linkId, LinkCommand(orderId, productId));
    }

    [Test]
    public async Task CreateEntityAsync_WithTwoReferencesWhenSourceFailsFourTimes_ShouldRollbackBothTargets()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var (order, orderId, product, productId) = await CreateOrderAndCustomerAsync(Cluster, tenantId);
        var linkId = Guid.CreateVersion7();
        FailingWrites.FailNext(linkId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(CreateLinkAsync);

        // Assert
        (await EntityDefinitionGrainSetup.GetGrain(Cluster, linkId, tenantId).GetAsync()).ShouldBeNull();
        await AssertPairAsync(tenantId, order, product, [], []);

        Task CreateLinkAsync() => Gate(Cluster, tenantId).CreateEntityAsync(linkId, LinkCommand(orderId, productId));
    }

    private static RemoveEntityReferenceGrainCommand RemoveBuyerCommand() => new() { SchemaName = "buyerId" };

    private static async Task AssertPairAsync(
        Guid tenantId, IEntityDefinitionGrain first, IEntityDefinitionGrain second,
        string[] firstNames, string[] secondNames)
    {
        (await NamesInAsync(first)).ShouldBe(firstNames);
        (await NamesInAsync(second)).ShouldBe(secondNames);
        PendingStoreSpy.GetSnapshot(tenantId).ShouldBeNull();
    }
}