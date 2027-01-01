using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainRelationshipTests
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

    [TestCase("ManyToOne", true)]
    [TestCase("OneToMany", false)]
    [TestCase("OneToOne", true)]
    public async Task AddReferenceAsync_AnyCardinality_ShouldNameBothSidesAndMarkOneOwner(string type, bool declaringOwns)
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, order.GetPrimaryKey(), customerId, "buyer", type, "customer");

        // Assert
        var forward = (await order.GetAsync())!.References.Single();
        var reverse = (await customer.GetAsync())!.References.Single();
        AssertPair(forward, reverse, declaringOwns);
    }

    [TestCase("ManyToOne", true)]
    [TestCase("OneToMany", false)]
    [TestCase("OneToOne", true)]
    public async Task CreateAsync_WithReferences_ShouldNameBothSidesAndMarkOneOwner(string type, bool declaringOwns)
    {
        // Arrange
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster);

        // Act
        var created = await EntityDefinitionGrainSetup.GetGate(Cluster).CreateEntityAsync(
            order.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(displayName: "Order", references: [Parameter(customerId, type, "buyer")]));

        // Assert
        var reverse = (await customer.GetAsync())!.References.Single();
        AssertPair(created.Entity!.References.Single(), reverse, declaringOwns);
    }

    [Test]
    public async Task CreateAsync_TwoReferencesToOneTarget_ShouldPairTheSuffixedNames()
    {
        // Arrange
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster);

        // Act
        var created = await EntityDefinitionGrainSetup.GetGate(Cluster).CreateEntityAsync(
            order.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(
                displayName: "Order",
                references: [Parameter(customerId, "ManyToOne"), Parameter(customerId, "ManyToOne")]));

        // Assert
        AssertSuffixedPairs(
            created.Entity!, (await customer.GetAsync())!, ["customerId", "customer2Id"], ["orderIds", "order2Ids"]);
    }

    [Test]
    public async Task AddReferenceAsync_TwoGeneratedNames_ShouldPairTheSuffixedNames()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, order.GetPrimaryKey(), customerId, "", "ManyToOne", "customer");
        await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, order.GetPrimaryKey(), customerId, "", "OneToOne", "customer");

        // Assert
        AssertSuffixedPairs(
            (await order.GetAsync())!, (await customer.GetAsync())!, ["customerId", "customer2Id"], ["orderIds", "orderId"]);
    }

    [TestCase("ManyToOne", "employeeId", "employeeIds")]
    [TestCase("OneToMany", "employeeIds", "employeeId")]
    [TestCase("OneToOne", "employeeId", "employee2Id")]
    public async Task AddReferenceAsync_SelfReferenceNamedAfterItsEntity_ShouldGiveTheSidesTwoNames(
        string type, string expected, string expectedReverse)
    {
        // Arrange
        var (employee, employeeId) = await CreateEntityAsync(Cluster, "Employee");

        // Act
        await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, employeeId, employeeId, "employee", type, "employee");

        // Assert
        AssertSelfPair((await employee.GetAsync())!.References, expected, expectedReverse);
    }

    [Test]
    public async Task CreateAsync_SelfReferenceNamedAfterItsEntity_ShouldGiveTheSidesTwoNames()
    {
        // Arrange
        var employeeId = Guid.CreateVersion7();
        var employee = EntityDefinitionGrainSetup.GetGrain(Cluster, employeeId);

        // Act
        var created = await employee.CreateAsync(EntityDefinitionGrainCommands.Create(
            displayName: "Employee", references: [Parameter(employeeId, "OneToOne", "employee")]));

        // Assert
        AssertSelfPair(created.Entity!.References, "employeeId", "employee2Id");
    }

    [Test]
    public async Task AddReferenceAsync_SelfReferenceWithLongestName_ShouldShortenTheCounterpart()
    {
        // Arrange
        var name = new string('a', 64);
        var (entity, entityId) = await CreateEntityAsync(Cluster, name);

        // Act
        var result = await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, entityId, entityId, name, "OneToOne", name);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await ReadNamesAsync(entity)).ShouldBe([$"{name[..62]}Id", $"{name[..61]}2Id"]);
    }

    [Test]
    public async Task CreateAsync_InvalidReferenceType_ShouldLeaveTheEntityUncreated()
    {
        // Arrange
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster);

        // Act
        var result = await EntityDefinitionGrainSetup.GetGate(Cluster).CreateEntityAsync(
            order.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(displayName: "Order", references: [Parameter(customerId, "invalid")]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        (await order.GetAsync()).ShouldBeNull();
        (await order.CreateAsync(EntityDefinitionGrainCommands.Create(displayName: "Order"))).IsSuccess.ShouldBeTrue();
    }

    [TestCase("orderIds", "payerId", "order2Ids")]
    [TestCase("order2Ids", "buyerId", "orderIds")]
    public async Task RemoveReferenceAsync_FromTheOtherSide_ShouldKeepTheOtherRelationship(
        string removed, string keptOnOrder, string keptOnCustomer)
    {
        // Arrange
        var (order, customer) = await CreateTwoRelationshipsAsync();

        // Act
        await RemoveAsync(Cluster, customer.GetPrimaryKey(), removed);

        // Assert
        (await ReadNamesAsync(order)).ShouldBe([keptOnOrder]);
        (await ReadNamesAsync(customer)).ShouldBe([keptOnCustomer]);
    }

    [Test]
    public async Task RemoveReferenceAsync_OldAutomaticSide_ShouldRemoveTheCustomNamedCounterpart()
    {
        // Arrange
        var (order, customer) = await CreateOldRelationshipAsync();

        // Act
        var result = await RemoveAsync(Cluster, customer.GetPrimaryKey(), "order");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await ReadNamesAsync(order)).ShouldBeEmpty();
    }

    [Test]
    public async Task RemoveReferenceAsync_OldDeclaringSide_ShouldRemoveTheAutomaticCounterpart()
    {
        // Arrange
        var (order, customer) = await CreateOldRelationshipAsync();

        // Act
        await RemoveAsync(Cluster, order.GetPrimaryKey(), "buyer");

        // Assert
        (await ReadNamesAsync(customer)).ShouldBeEmpty();
    }

    [Test]
    public async Task RemoveReferenceAsync_LeftoverSide_ShouldNotRemoveAnotherRelationship()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await AddOldSideAsync(order, customerId, "leftover", reverseSchemaName: "order");
        await AddOldSideAsync(order, customerId, "buyer", reverseSchemaName: "order");
        await AddOldSideAsync(customer, orderId, "order", reverseSchemaName: "buyer");

        // Act
        await RemoveAsync(Cluster, order.GetPrimaryKey(), "leftover");

        // Assert
        (await ReadNamesAsync(customer)).ShouldBe(["order"]);
    }

    private async Task<(IEntityDefinitionGrain Order, IEntityDefinitionGrain Customer)> CreateTwoRelationshipsAsync()
    {
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, order.GetPrimaryKey(), customerId, "buyer", "ManyToOne", "customer");
        await EntityDefinitionGrainSetup.AddReferenceAsync(Cluster, order.GetPrimaryKey(), customerId, "payer", "ManyToOne", "customer");
        return (order, customer);
    }

    private async Task<(IEntityDefinitionGrain Order, IEntityDefinitionGrain Customer)> CreateOldRelationshipAsync()
    {
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await AddOldSideAsync(order, customerId, "buyer", reverseSchemaName: "order");
        await AddOldSideAsync(customer, orderId, "order");
        return (order, customer);
    }

    private static void AssertPair(EntityReferenceGrainDto forward, EntityReferenceGrainDto reverse, bool declaringOwns)
    {
        forward.ReverseSchemaName.ShouldBe(reverse.SchemaName);
        reverse.ReverseSchemaName.ShouldBe(forward.SchemaName);
        forward.OwnsLink.ShouldBe(declaringOwns);
        reverse.OwnsLink.ShouldBe(!declaringOwns);
    }

    private static void AssertSuffixedPairs(
        EntityDefinitionGrainDto source,
        EntityDefinitionGrainDto target,
        string[] expectedSourceNames,
        string[] expectedTargetNames)
    {
        source.References.Select(SchemaNameOf).ShouldBe(expectedSourceNames);
        source.References.Select(ReverseSchemaNameOf).ShouldBe(expectedTargetNames);
        target.References.Select(SchemaNameOf).ShouldBe(expectedTargetNames);
        target.References.Select(ReverseSchemaNameOf).ShouldBe(expectedSourceNames);
    }

    private static void AssertSelfPair(EntityReferenceGrainDto[] references, string expected, string expectedReverse)
    {
        references.Select(SchemaNameOf).ShouldBe([expected, expectedReverse]);
        references.Select(ReverseSchemaNameOf).ShouldBe([expectedReverse, expected]);
        references.Select(OwnsLinkOf).ShouldBe([true, false], ignoreOrder: true);
    }
}