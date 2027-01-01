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
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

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
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer") with { Name = "Buyer" });

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer") with { Name = name, ReverseName = "Other" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
        (await order.GetAsync())!.References.Length.ShouldBe(1);
        (await customer.GetAsync())!.References.Length.ShouldBe(1);
    }

    [Test]
    public async Task AddReferenceAsync_TakenReverseName_ShouldFailAndSaveNothing()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer") with { Name = "Buyer", ReverseName = "Orders" });

        // Act
        var result = await Gate(Cluster).AddAsync(
            orderId,
            Add(customerId, "Customer") with { Name = "Payer", ReverseName = "orders" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
        (await order.GetAsync())!.References.Length.ShouldBe(1);
        (await customer.GetAsync())!.References.Length.ShouldBe(1);
    }

    [Test]
    public async Task AddReferenceAsync_BlankNames_ShouldNumberTheTakenDefault()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

        // Act
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer"));

        // Assert
        (await order.GetAsync())!.References.Select(NameOf).ShouldBe(["Customer", "Customer 2"]);
        (await customer.GetAsync())!.References.Select(NameOf).ShouldBe(["Order", "Order 2"]);
    }

    [Test]
    public async Task UpdateReferenceAsync_TakenName_ShouldFail()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId") with { Name = "Buyer" });
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "payerId") with { Name = "Payer", ReverseName = "Paid" });

        // Act
        var result = await Gate(Cluster).UpdateAsync(
            orderId,
            Update(await ETagAsync(order), "buyerId") with { Name = "payer" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
    }

    [Test]
    public async Task UpdateReferenceAsync_TakenReverseName_ShouldFailAndKeepBothSides()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId") with { Name = "Buyer" });
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "payerId") with { Name = "Payer", ReverseName = "Paid" });

        // Act
        var result = await Gate(Cluster).UpdateAsync(
            orderId,
            Update(await ETagAsync(order), "buyerId") with { Name = "Buyer", ReverseName = "Paid" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
        (await SideAsync(order, "buyerId")).Name.ShouldBe("Buyer");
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
        var result = await Gate(Cluster).CreateEntityAsync(
            order.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(displayName: "Order", references: [side, side]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
        (await customer.GetAsync())!.References.ShouldBeEmpty();
    }

    [TestCase("Reports", "Lead", EntityDefinitionGrainResult.NameTakenCode)]
    [TestCase("Lead", "Reports", EntityDefinitionGrainResult.RelatedNameTakenCode)]
    public async Task AddReferenceAsync_ToItselfWithATakenName_ShouldSayWhichSide(
        string name, string reverseName, string code)
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(Add(personId, "Person") with { Name = "Manager", ReverseName = "Reports" });

        // Act
        var result = await person.AddReferenceAsync(
            Add(personId, "Person") with { Name = name, ReverseName = reverseName });

        // Assert
        result.ErrorCode.ShouldBe(code);
        (await person.GetAsync())!.References.Length.ShouldBe(2);
    }

    [TestCase("Reports", "Lead", EntityDefinitionGrainResult.NameTakenCode)]
    [TestCase("Lead", "Manager", EntityDefinitionGrainResult.RelatedNameTakenCode)]
    public async Task UpdateReferenceAsync_ToItselfWithATakenName_ShouldSayWhichSide(
        string name, string reverseName, string code)
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(
            Add(personId, "Person", "leadId") with { Name = "Manager", ReverseName = "Reports" });
        await person.AddReferenceAsync(
            Add(personId, "Person", "mentorId") with { Name = "Mentor", ReverseName = "Mentees" });

        // Act
        var command = Update(await ETagAsync(person), "mentorId") with { Name = name, ReverseName = reverseName };
        var result = await person.UpdateReferenceAsync(command);

        // Assert
        result.ErrorCode.ShouldBe(code);
        (await SideAsync(person, "mentorId")).Name.ShouldBe("Mentor");
    }

    [Test]
    public async Task CreateAsync_TakenReverseName_ShouldSayItIsTheRelatedSide()
    {
        // Arrange
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var order = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var side = Parameter(customerId, "ManyToOne") with { ReverseName = "Orders" };

        // Act
        var result = await Gate(Cluster).CreateEntityAsync(
            order.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(
                displayName: "Order",
                references: [side with { Name = "Buyer" }, side with { Name = "Payer" }]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
        (await customer.GetAsync())!.References.ShouldBeEmpty();
    }

    [Test]
    public async Task CreateAsync_ToItselfWithOneNameOnBothSides_ShouldSayItIsTheRelatedSide()
    {
        // Arrange
        var personId = Guid.CreateVersion7();
        var person = EntityDefinitionGrainSetup.GetGrain(Cluster, personId);
        var side = Parameter(personId, "ManyToOne") with { Name = "Manager", ReverseName = "Manager" };

        // Act
        var result = await person.CreateAsync(
            EntityDefinitionGrainCommands.Create(displayName: "Person", references: [side]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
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