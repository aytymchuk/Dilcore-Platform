using Dilcore.Tests.Common.Fixtures;
using Orleans.Runtime;
using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainFailedSaveTests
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
    public async Task AddReferenceAsync_WhenOwnSaveFails_ShouldLeaveNeitherSide()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        (await ReadNamesAsync(order)).ShouldBeEmpty();
        (await ReadNamesAsync(customer)).ShouldBeEmpty();

        Task ActAsync() => Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId"));
    }

    [Test]
    public async Task CreateAsync_WhenOwnSaveFails_ShouldLeaveNothing()
    {
        // Arrange
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var orderId = Guid.CreateVersion7();
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster, orderId);
        var command = EntityDefinitionGrainCommands.Create(
            displayName: "Order", references: [Parameter(customerId, "ManyToOne", "buyerId")]);
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        (await order.GetAsync()).ShouldBeNull();
        (await ReadNamesAsync(customer)).ShouldBeEmpty();

        Task ActAsync() => Gate(Cluster).CreateEntityAsync(orderId, command);
    }

    [Test]
    public async Task CreateAsync_WithTwoReferencesWhenOwnSaveFails_ShouldUndoBoth()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (product, productId) = await CreateEntityAsync(Cluster, "Product");
        var linkId = Guid.CreateVersion7();
        var link = EntityDefinitionGrainSetup.GetGrain(Cluster, linkId);
        var command = CreateLinkCommand(orderId, productId);
        FailingWrites.FailNext(linkId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        (await link.GetAsync()).ShouldBeNull();
        (await ReadNamesAsync(order)).ShouldBeEmpty();
        (await ReadNamesAsync(product)).ShouldBeEmpty();

        Task ActAsync() => Gate(Cluster).CreateEntityAsync(linkId, command);
    }

    [Test]
    public async Task RemoveReferenceAsync_WhenOwnSaveFails_ShouldKeepBothSides()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        (await ReadNamesAsync(order)).ShouldBe(["buyerId"]);
        (await SideAsync(customer, "paidOrderIds")).Name.ShouldBe("Paid orders");

        Task ActAsync() => RemoveAsync(Cluster, orderId, "buyerId");
    }

    [Test]
    public async Task UpdateReferenceAsync_WhenOwnSaveFails_ShouldRestoreTheOtherSide()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
        var command = Update(await ETagAsync(order), "buyerId");
        FailingWrites.FailNext(orderId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        await AssertOriginalTextsAsync(order, customer);

        Task ActAsync() => Gate(Cluster).UpdateAsync(orderId, command);
    }

    [Test]
    public async Task UpdateReferenceAsync_WhenTheOtherSaveFails_ShouldChangeNothing()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
        var command = Update(await ETagAsync(order), "buyerId");
        FailingWrites.FailNext(customerId, 4);

        // Act
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Assert
        await AssertOriginalTextsAsync(order, customer);

        Task ActAsync() => Gate(Cluster).UpdateAsync(orderId, command);
    }

    [Test]
    public async Task AddReferenceAsync_WhenOwnSaveFails_ShouldNotRetireTheNames()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        FailingWrites.FailNext(orderId, 4);
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Act
        var result = await ActAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await ReadNamesAsync(customer)).ShouldBe(["paidOrderIds"]);

        Task<EntityDefinitionGrainResult> ActAsync() =>
            Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
    }

    [Test]
    public async Task RemoveReferenceAsync_WhenOwnSaveFails_ShouldFreeTheRestoredName()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());
        FailingWrites.FailNext(orderId, 4);
        await Should.ThrowAsync<OrleansException>(ActAsync);

        // Act
        var command = Add(customerId, "Customer", "second") with { RequestedReverseSchemaName = "paidOrderIds" };
        var result = await Gate(Cluster).AddAsync(orderId, command);

        // Assert: the name is taken by the side that stayed, and is not retired.
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedSchemaNameTakenCode);
        (await ReadNamesAsync(customer)).ShouldBe(["paidOrderIds"]);

        Task ActAsync() => RemoveAsync(Cluster, orderId, "buyerId");
    }

    [Test]
    public async Task UpdateAsync_WhenSaveFails_ShouldNotRetireTheRemovedField()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster, id);
        FieldDefinitionGrainDto[] fields = [FieldDefinitionGrainDtoFactory.Create("price", "Price", "Number")];
        await grain.CreateAsync(EntityDefinitionGrainCommands.Create(fields: fields));
        var eTag = await ETagAsync(grain);
        FailingWrites.FailNext(id);
        await Should.ThrowAsync<OrleansException>(RemoveFieldAsync);

        // Act
        var result = await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand { ETag = eTag, Fields = fields });

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);

        Task RemoveFieldAsync() =>
            grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand { ETag = eTag, Fields = [] });
    }

    private static CreateEntityDefinitionGrainCommand CreateLinkCommand(Guid firstId, Guid secondId) =>
        EntityDefinitionGrainCommands.Create(
            displayName: "Order product",
            references: [Parameter(firstId, "ManyToOne", "order"), Parameter(secondId, "ManyToOne", "product")]);

    private static async Task AssertOriginalTextsAsync(IEntityDefinitionGrain order, IEntityDefinitionGrain customer)
    {
        var forward = await SideAsync(order, "buyerId");
        forward.Name.ShouldBe("Buyer");
        forward.Description.ShouldBe("Who pays");
        var reverse = await SideAsync(customer, "paidOrderIds");
        reverse.Name.ShouldBe("Paid orders");
        reverse.Description.ShouldBe("Orders to pay");
    }
}