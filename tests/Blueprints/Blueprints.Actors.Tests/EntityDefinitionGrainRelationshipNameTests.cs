using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainRelationshipNameTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task AddReferenceAsync_NewRelationship_ShouldGiveEachSideItsOwnId()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        var result = await order.AddReferenceAsync(Add(customerId, "Customer"));

        // Assert
        var forward = result.Entity!.References.Single().RelationshipId.ShouldNotBeNull();
        var reverse = (await customer.GetAsync())!.References.Single().RelationshipId.ShouldNotBeNull();
        forward.ShouldNotBe(reverse);
    }

    [TestCase("buyer")]
    [TestCase("  BUYER ")]
    public async Task AddReferenceAsync_TakenName_ShouldFailAndSaveNothing(string name)
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await order.AddReferenceAsync(Add(customerId, "Customer") with { Name = "Buyer" });

        // Act
        var result = await order.AddReferenceAsync(Add(customerId, "Customer") with { Name = name, ReverseName = "Other" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
        (await order.GetAsync())!.References.Length.ShouldBe(1);
        (await customer.GetAsync())!.References.Length.ShouldBe(1);
    }

    [Test]
    public async Task AddReferenceAsync_TakenReverseName_ShouldFailAndSaveNothing()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await order.AddReferenceAsync(Add(customerId, "Customer") with { Name = "Buyer", ReverseName = "Orders" });

        // Act
        var result = await order.AddReferenceAsync(
            Add(customerId, "Customer") with { Name = "Payer", ReverseName = "orders" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
        (await order.GetAsync())!.References.Length.ShouldBe(1);
        (await customer.GetAsync())!.References.Length.ShouldBe(1);
    }

    [Test]
    public async Task AddReferenceAsync_BlankNames_ShouldNumberTheTakenDefault()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await order.AddReferenceAsync(Add(customerId, "Customer"));

        // Act
        await order.AddReferenceAsync(Add(customerId, "Customer"));

        // Assert
        (await order.GetAsync())!.References.Select(NameOf).ShouldBe(["Customer", "Customer 2"]);
        (await customer.GetAsync())!.References.Select(NameOf).ShouldBe(["Order", "Order 2"]);
    }

    [Test]
    public async Task UpdateReferenceAsync_TakenName_ShouldFail()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await order.AddReferenceAsync(Add(customerId, "Customer", "buyer") with { Name = "Buyer" });
        await order.AddReferenceAsync(Add(customerId, "Customer", "payer") with { Name = "Payer", ReverseName = "Paid" });

        // Act
        var result = await order.UpdateReferenceAsync(
            Update(await ETagAsync(order), "buyer") with { Name = "payer" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
    }

    [Test]
    public async Task UpdateReferenceAsync_TakenReverseName_ShouldFailAndKeepBothSides()
    {
        // Arrange
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await order.AddReferenceAsync(Add(customerId, "Customer", "buyer") with { Name = "Buyer" });
        await order.AddReferenceAsync(Add(customerId, "Customer", "payer") with { Name = "Payer", ReverseName = "Paid" });

        // Act
        var result = await order.UpdateReferenceAsync(
            Update(await ETagAsync(order), "buyer") with { ReverseName = "Paid" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
        (await SideAsync(order, "buyer")).Name.ShouldBe("Buyer");
        (await customer.GetAsync())!.References.Select(NameOf).ShouldBe(["Order", "Paid"]);
    }

    [Test]
    public async Task CreateAsync_TwoReferencesWithOneName_ShouldFail()
    {
        // Arrange
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var side = Parameter(customerId, "ManyToOne") with { Name = "Buyer" };

        // Act
        var result = await order.CreateAsync(
            EntityDefinitionGrainCommands.Create(displayName: "Order", references: [side, side]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
        (await customer.GetAsync())!.References.ShouldBeEmpty();
    }

    [Test]
    public async Task DeleteAsync_OnlyRelatedToItself_ShouldDelete()
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(Add(personId, "Person"));

        // Act
        var result = await person.DeleteAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private static string? NameOf(EntityReferenceGrainDto side) => side.Name;
}