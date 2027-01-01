using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>A relationship's schema name ends with Id for one related record and Ids for many.</summary>
[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainSchemaNameSuffixTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [TestCase("ManyToOne", null, null, "customerId", "orderIds")]
    [TestCase("OneToMany", null, null, "customerIds", "orderId")]
    [TestCase("OneToOne", null, null, "customerId", "orderId")]
    [TestCase("ManyToOne", "buyer", "bought", "buyerId", "boughtIds")]
    [TestCase("ManyToOne", "buyerId", "boughtIds", "buyerId", "boughtIds")]
    [TestCase("ManyToOne", "buyerIds", "boughtId", "buyerId", "boughtIds")]
    public async Task AddReferenceAsync_Names_ShouldEndAsTheCardinalitySays(
        string type, string? typed, string? typedReverse, string expected, string expectedReverse)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var command = Add(customerId, "Customer", typed) with
        {
            ReferenceType = type,
            RequestedReverseSchemaName = typedReverse
        };

        // Act
        await Gate(Cluster).AddAsync(orderId, command);

        // Assert
        (await ReadNamesAsync(order)).ShouldBe([expected]);
        (await ReadNamesAsync(customer)).ShouldBe([expectedReverse]);
    }

    [Test]
    public async Task AddReferenceAsync_Again_ShouldNumberBeforeTheSuffix()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

        // Act
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

        // Assert
        (await ReadNamesAsync(order)).ShouldBe(["customerId", "customer2Id"]);
        (await ReadNamesAsync(customer)).ShouldBe(["orderIds", "order2Ids"]);
    }

    [Test]
    public async Task AddReferenceAsync_ToItself_ShouldNumberTheSecondSide()
    {
        // Arrange
        var (employee, employeeId) = await CreateEntityAsync(Cluster, "Employee");

        // Act
        await Gate(Cluster).AddAsync(employeeId, Add(employeeId, "Employee") with { ReferenceType = "OneToOne" });

        // Assert
        (await ReadNamesAsync(employee)).ShouldBe(["employeeId", "employee2Id"]);
    }

    [TestCase("buyer", null, EntityDefinitionGrainResult.SchemaNameTakenCode)]
    [TestCase(null, "BOUGHT", EntityDefinitionGrainResult.RelatedSchemaNameTakenCode)]
    public async Task AddReferenceAsync_TypedNameOfAnotherSide_ShouldBeRefused(string? typed, string? reverse, string code)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var first = Add(customerId, "Customer", "buyer") with { RequestedReverseSchemaName = "bought" };
        await Gate(Cluster).AddAsync(orderId, first);
        var second = Add(customerId, "Customer", typed) with { RequestedReverseSchemaName = reverse };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, second);

        // Assert
        result.ErrorCode.ShouldBe(code);
        (await ReadNamesAsync(order)).ShouldBe(["buyerId"]);
    }

    [Test]
    public async Task UpdateAndRemove_SideWithoutSuffix_ShouldKeepItsName()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await AddOldSideAsync(order, customerId, "buyer", reverseSchemaName: "order");
        await AddOldSideAsync(customer, orderId, "order", reverseSchemaName: "buyer");

        // Act
        var updated = await Gate(Cluster).UpdateAsync(orderId, Update(await ETagAsync(order), "buyer"));
        var namesAfterUpdate = await ReadNamesAsync(order);
        var removed = await RemoveAsync(Cluster, orderId, "buyer");

        // Assert
        updated.IsSuccess.ShouldBeTrue();
        namesAfterUpdate.ShouldBe(["buyer"]);
        removed.IsSuccess.ShouldBeTrue();
    }
}