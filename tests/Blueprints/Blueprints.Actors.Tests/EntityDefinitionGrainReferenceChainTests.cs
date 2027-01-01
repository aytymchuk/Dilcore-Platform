using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>A side cannot newly take a name that a base, or an entity based on its entity, has.</summary>
[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainReferenceChainTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [TestCase("Employer", "Staff", EntityDefinitionGrainResult.NameTakenCode)]
    [TestCase("Buyer", "employer ", EntityDefinitionGrainResult.RelatedNameTakenCode)]
    public async Task AddReferenceAsync_TakenName_ShouldNameTheHolder(string name, string reverseName, string code)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var command = Add(customerId, "Customer") with { Name = name, ReverseName = reverseName };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, command with
        {
            Chain = Chain("Employer"),
            RelatedChain = Chain("Employer")
        });

        // Assert
        result.ErrorCode.ShouldBe(code);
        result.ErrorMessage.ShouldBe("\"Contact\" already has a relationship called \"Employer\".");
        (await order.GetAsync())!.References.ShouldBeEmpty();
        (await customer.GetAsync())!.References.ShouldBeEmpty();
    }

    [Test]
    public async Task AddReferenceAsync_NameOfADerivedEntityOfTheRelatedOne_ShouldNameThatOne()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var command = Add(customerId, "Customer") with { ReverseName = "Orders" };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, command with { RelatedChain = Chain("Orders", isDerived: true) });

        // Assert
        result.ErrorMessage.ShouldBe(
            "\"Contact\", which is based on \"Customer\", already has a relationship called \"Orders\".");
    }

    [TestCase("employer", null, EntityDefinitionGrainResult.SchemaNameTakenCode)]
    [TestCase(null, "EMPLOYER", EntityDefinitionGrainResult.RelatedSchemaNameTakenCode)]
    public async Task AddReferenceAsync_TakenSchemaName_ShouldBeRefused(string? schema, string? reverse, string code)
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var command = Add(customerId, "Customer") with { SchemaName = schema, RequestedReverseSchemaName = reverse };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, command with
        {
            Chain = Chain("Employer", "employerId"),
            RelatedChain = Chain("Employer", "employerIds")
        });

        // Assert
        result.ErrorCode.ShouldBe(code);
    }

    [Test]
    public async Task AddReferenceAsync_TakenNameAndSchemaName_ShouldRefuseTheName()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var command = Add(customerId, "Customer", "employer") with { Name = "Employer" };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, command with { Chain = Chain("Employer") });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.NameTakenCode);
    }

    [Test]
    public async Task AddReferenceAsync_BlankNames_ShouldNumberAroundTheChain()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        var chain = Chain("Customer", "customerId");
        var command = Add(customerId, "Customer") with { RelatedEntityDisplayName = "Customer", SchemaName = null };

        // Act
        var result = await Gate(Cluster).AddAsync(orderId, command with { Chain = chain });

        // Assert
        var side = result.Entity!.References.Single();
        side.Name.ShouldBe("Customer 2");
        side.SchemaName.ShouldBe("customer2Id");
    }

    [TestCase("Employer", "Staff", EntityDefinitionGrainResult.NameTakenCode)]
    [TestCase("Buyer", "Employer", EntityDefinitionGrainResult.RelatedNameTakenCode)]
    public async Task UpdateReferenceAsync_NewTakenName_ShouldBeRefused(string name, string reverseName, string code)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId") with { Name = "Buyer" });
        var command = Update(await ETagAsync(order), "buyerId") with { Name = name, ReverseName = reverseName };

        // Act
        var result = await Gate(Cluster).UpdateAsync(orderId, command with
        {
            Chain = Chain("Employer"),
            RelatedChain = Chain("Employer")
        });

        // Assert
        result.ErrorCode.ShouldBe(code);
    }

    [Test]
    public async Task UpdateReferenceAsync_NameOfADerivedEntityOfTheRelatedOne_ShouldNameThatOne()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId"));
        var command = Update(await ETagAsync(order), "buyerId") with { ReverseName = "Orders" };

        // Act
        var result = await Gate(Cluster).UpdateAsync(
            orderId,
            command with { RelatedChain = Chain("Orders", isDerived: true) });

        // Assert
        result.ErrorMessage.ShouldBe(
            "\"Contact\", which is based on \"Customer\", already has a relationship called \"Orders\".");
    }

    [Test]
    public async Task AddReferenceAsync_NameTheRelatedEntityHas_ShouldSayItWithoutAnId()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId") with { ReverseName = "Orders" });

        // Act
        var result = await Gate(Cluster).AddAsync(
            orderId,
            Add(customerId, "Customer", "payerId") with { Name = "Payer", ReverseName = "Orders" });

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
        result.ErrorMessage.ShouldNotStartWith("'");
    }

    [Test]
    public async Task CreateAsync_NameTheRelatedEntityHas_ShouldSayItWithoutAnId()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId") with { ReverseName = "Orders" });
        var side = Parameter(customerId, "ManyToOne") with { Name = "Client", ReverseName = "Orders" };
        var invoice = EntityDefinitionGrainSetup.GetGrain(Cluster);

        // Act
        var result = await Gate(Cluster).CreateEntityAsync(
            invoice.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(displayName: "Invoice", references: [side]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
        result.ErrorMessage.ShouldNotStartWith("'");
    }

    [Test]
    public async Task UpdateReferenceAsync_UnchangedClashingNames_ShouldStaySaveable()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(
            orderId,
            Add(customerId, "Customer", "buyerId") with { Name = "Employer", ReverseName = "Orders" });
        var command = Update(await ETagAsync(order), "buyerId") with { Name = "Employer", ReverseName = "Orders" };

        // Act
        var result = await Gate(Cluster).UpdateAsync(orderId, command with
        {
            Chain = Chain("Employer"),
            RelatedChain = Chain("Orders")
        });

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task UpdateReferenceAsync_OneNewNameOnBothSidesOfOneChain_ShouldBeRefused()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (_, customerId) = await CreateEntityAsync(Cluster, "Customer");
        await Gate(Cluster).AddAsync(orderId, Add(customerId, "Customer", "buyerId"));
        var command = Update(await ETagAsync(order), "buyerId") with { Name = "Peer", ReverseName = "Peer" };

        // Act
        var result = await Gate(Cluster).UpdateAsync(orderId, command with
        {
            Chain = new ReferenceChain { BaseIds = [customerId] },
            RelatedChain = new ReferenceChain { DerivedIds = [orderId] }
        });

        // Assert
        result.IsSuccess.ShouldBeFalse();
    }

    [Test]
    public async Task CreateAsync_OneReverseNameAlongTheNewEntitysOwnChain_ShouldBeRefused()
    {
        // Arrange
        var (contact, contactId) = await CreateEntityAsync(Cluster, "Contact");
        var person = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var side = OnItsBase(contactId, "Mentor", "Mentor");

        // Act
        var result = await Gate(Cluster).CreateEntityAsync(
            person.GetPrimaryKey(),
            EntityDefinitionGrainCommands.Create(displayName: "Person", references: [side]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedNameTakenCode);
        result.ErrorMessage.ShouldBe(
            "\"Person\", which is based on \"Contact\", already has a relationship called \"Mentor\".");
        result.ErrorPath.ShouldBe("references[0]");
        (await contact.GetAsync())!.References.ShouldBeEmpty();
    }

    private static EntityReferenceGrainParameter OnItsBase(Guid baseId, string name, string reverseName) =>
        Parameter(baseId, "ManyToOne") with
        {
            Name = name,
            ReverseName = reverseName,
            Chain = new ReferenceChain { BaseIds = [baseId] }
        };

    private static ReferenceChain Chain(string name, string? schemaName = null, bool isDerived = false) => new()
    {
        Taken =
        [
            new TakenReferenceName
            {
                EntityId = Guid.CreateVersion7(),
                OwnerDisplayName = "Contact",
                IsOwnerDerived = isDerived,
                Name = name,
                SchemaName = schemaName ?? name.ToLowerInvariant()
            }
        ]
    };
}