using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainRelationshipTextTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task AddReferenceAsync_WithoutNames_ShouldSuggestTheRelatedEntityName()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId"));

        // Assert
        (await SideAsync(order, "buyerId")).Name.ShouldBe("Customer");
        (await SideAsync(customer, "orderIds")).Name.ShouldBe("Order");
    }

    [Test]
    public async Task AddReferenceAsync_WithBothSides_ShouldKeepEachSidesValues()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());

        // Assert
        var forward = await SideAsync(order, "buyerId");
        forward.Name.ShouldBe("Buyer");
        forward.Description.ShouldBe("Who pays");
        forward.ReverseSchemaName.ShouldBe("paidOrderIds");
        var reverse = await SideAsync(customer, "paidOrderIds");
        reverse.Name.ShouldBe("Paid orders");
        reverse.Description.ShouldBe("Orders to pay");
    }

    [Test]
    public async Task CreateAsync_WithTwoNamedReferences_ShouldKeepBothSidesOfEach()
    {
        // Arrange
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster);

        // Act
        var created = await Gate(Cluster).CreateEntityAsync(order.GetPrimaryKey(), OrderWithTwoCustomers(customerId));

        // Assert
        created.IsSuccess.ShouldBeTrue(created.ErrorMessage);
        (await SideAsync(order, "billingId")).ReverseSchemaName.ShouldBe("billedIds");
        (await SideAsync(customer, "billedIds")).Name.ShouldBe("Billed");
        (await SideAsync(order, "shippingId")).Name.ShouldBe("Customer");
        (await SideAsync(customer, "orderIds")).ReverseSchemaName.ShouldBe("shippingId");
    }

    [Test]
    public async Task AddReferenceAsync_ToItself_ShouldKeepBothSides()
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");

        // Act
        await person.AddReferenceAsync(Add(personId, "Person", "managerId").Named());

        // Assert
        (await SideAsync(person, "managerId")).ReverseSchemaName.ShouldBe("paidOrderIds");
        (await SideAsync(person, "paidOrderIds")).Name.ShouldBe("Paid orders");
    }

    [Test]
    public async Task UpdateReferenceAsync_FromTheOtherSide_ShouldChangeBothSides()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId").Named());

        // Act
        var result = await Gate(Cluster).UpdateAsync(customerId, Update(await ETagAsync(customer), "paidOrderIds"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await SideAsync(customer, "paidOrderIds")).Name.ShouldBe("Payer");
        var other = await SideAsync(order, "buyerId");
        other.Name.ShouldBe("Bills");
        other.Description.ShouldBe("Bills to pay");
        other.ReverseSchemaName.ShouldBe("paidOrderIds");
    }

    [Test]
    public async Task UpdateReferenceAsync_WithOldETag_ShouldChangeNothing()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId"));

        // Act
        var result = await Gate(Cluster).UpdateAsync(orderId, Update(await ETagAsync(order) + 1, "buyerId"));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ETagMismatchCode);
        (await SideAsync(order, "buyerId")).Name.ShouldBe("Customer");
        (await SideAsync(customer, "orderIds")).Name.ShouldBe("Order");
    }

    [Test]
    public async Task UpdateReferenceAsync_OnItself_ShouldChangeBothEntries()
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(Add(personId, "Person", "managerId").Named());

        // Act
        var result = await person.UpdateReferenceAsync(Update(await ETagAsync(person), "managerId"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await SideAsync(person, "managerId")).Name.ShouldBe("Payer");
        (await SideAsync(person, "paidOrderIds")).Name.ShouldBe("Bills");
    }

    [Test]
    public async Task UpdateReferenceAsync_UnknownRelationship_ShouldReturnNotFound()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");

        // Act
        var result = await order.UpdateReferenceAsync(Update(await ETagAsync(order), "missing"));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NotFoundCode);
    }

    [Test]
    public async Task UpdateReferenceAsync_WithoutTheOtherSide_ShouldChangeNothing()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await AddOldSideAsync(order, customerId, "buyer");

        // Act
        var result = await Gate(Cluster).UpdateAsync(orderId, Update(await ETagAsync(order), "buyer"));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        (await SideAsync(order, "buyer")).Name.ShouldNotBe("Payer");
    }

    [Test]
    public async Task Gate_ChangesFromBothEndsAtOnce_ShouldAllComplete()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId"));
        await Gate(Cluster).AddAsync(customerId, Add(orderId, "Order", "lastOrderId"));

        // Act
        var results = await Task.WhenAll(
            Gate(Cluster).RemoveAsync(orderId, new() { SchemaName = "buyerId" }),
            Gate(Cluster).RemoveAsync(customerId, new() { SchemaName = "lastOrderId" }));

        // Assert
        results.ShouldAllBe(result => result.IsSuccess);
        (await ReadNamesAsync(order)).ShouldBeEmpty();
        (await ReadNamesAsync(customer)).ShouldBeEmpty();
    }

    private static CreateEntityDefinitionGrainCommand OrderWithTwoCustomers(Guid customerId)
    {
        var billing = Parameter(customerId, "ManyToOne", "billingId") with
        {
            Name = "Billing",
            ReverseName = "Billed",
            RequestedReverseSchemaName = "billedIds"
        };
        var shipping = Parameter(customerId, "ManyToOne", "shippingId");
        return EntityDefinitionGrainCommands.Create(displayName: "Order", references: [billing, shipping]);
    }
}