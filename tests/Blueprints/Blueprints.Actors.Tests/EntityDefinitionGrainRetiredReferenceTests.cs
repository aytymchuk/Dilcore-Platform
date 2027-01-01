using Dilcore.Blueprints.Domain;
using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainRetiredReferenceTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task AddReferenceAsync_AfterRemoval_ShouldNotUseEitherNameAgain()
    {
        // Arrange
        var (order, customer, customerId) = await CreatePairAsync();
        await Gate(Cluster).AddAsync(order.GetPrimaryKey(), Add(customerId, "Customer"));
        await RemoveAsync(Cluster, order.GetPrimaryKey(), "customerId");

        // Act
        await Gate(Cluster).AddAsync(order.GetPrimaryKey(), Add(customerId, "Customer"));

        // Assert
        (await ReadNamesAsync(order)).ShouldBe(["customer2Id"]);
        (await ReadNamesAsync(customer)).ShouldBe(["order2Ids"]);
    }

    [TestCase("buyerId", null, EntityDefinitionGrainResult.RetiredSchemaNameCode)]
    [TestCase("otherId", "paidOrderIds", EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode)]
    public async Task AddReferenceAsync_RetiredNameAskedForDirectly_ShouldBeRejected(
        string name, string? reverseName, string code)
    {
        // Arrange
        var (order, customer, customerId) = await CreatePairAsync();
        await Gate(Cluster).AddAsync(order.GetPrimaryKey(), Add(customerId, "Customer", "buyerId").Named());
        await RemoveAsync(Cluster, order.GetPrimaryKey(), "buyerId");

        // Act
        var command = Add(customerId, "Customer", name) with { RequestedReverseSchemaName = reverseName };
        var result = await Gate(Cluster).AddAsync(order.GetPrimaryKey(), command);

        // Assert
        result.ErrorCode.ShouldBe(code);
        result.ErrorMessage.ShouldNotBeNull().ShouldContain("removed relationship");
        (await ReadNamesAsync(order)).ShouldBeEmpty();
        (await ReadNamesAsync(customer)).ShouldBeEmpty();
    }

    [TestCase("leadId", "otherIds", EntityDefinitionGrainResult.RetiredSchemaNameCode)]
    [TestCase("otherId", "reportIds", EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode)]
    public async Task AddReferenceAsync_ToItselfWithARetiredName_ShouldSayWhichSide(
        string name, string reverseName, string code)
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(
            Add(personId, "Person", "leadId") with { RequestedReverseSchemaName = "reportIds" });
        await RemoveAsync(Cluster, personId, "leadId");

        // Act
        var result = await person.AddReferenceAsync(
            Add(personId, "Person", name) with { RequestedReverseSchemaName = reverseName });

        // Assert
        result.ErrorCode.ShouldBe(code);
        (await ReadNamesAsync(person)).ShouldBeEmpty();
    }

    [Test]
    public async Task CreateAsync_RetiredReverseName_ShouldSayItIsTheRelatedSide()
    {
        // Arrange
        var (order, _, customerId) = await CreatePairAsync();
        await Gate(Cluster).AddAsync(order.GetPrimaryKey(), Add(customerId, "Customer", "buyerId").Named());
        await RemoveAsync(Cluster, order.GetPrimaryKey(), "buyerId");
        var side = Parameter(customerId, "ManyToOne") with { RequestedReverseSchemaName = "paidOrderIds" };

        // Act
        var result = await Gate(Cluster).CreateEntityAsync(
            Guid.CreateVersion7(),
            EntityDefinitionGrainCommands.Create(displayName: "Invoice", references: [side]));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.RelatedRetiredSchemaNameCode);
    }

    [Test]
    public async Task AddReferenceAsync_PastTheLimit_ShouldSayRelationships()
    {
        // Arrange
        var (order, _, customerId) = await CreatePairAsync();
        await AddNumberedSidesAsync(order, customerId, "side", EntityDefinitionLimits.MaxReferencesPerEntity);

        // Act
        var result = await Gate(Cluster).AddAsync(order.GetPrimaryKey(), Add(customerId, "Customer"));

        // Assert
        result.ErrorMessage.ShouldBe(
            $"Entity definition cannot have more than {EntityDefinitionLimits.MaxReferencesPerEntity} relationships.");
    }

    [Test]
    public async Task AddReferenceAsync_ToItselfAfterRemoval_ShouldNotUseTheNamesAgain()
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(Add(personId, "Person"));
        var removed = await ReadNamesAsync(person);
        await RemoveAsync(Cluster, personId, removed[0]);

        // Act
        var result = await person.AddReferenceAsync(Add(personId, "Person"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        var names = await ReadNamesAsync(person);
        names.Length.ShouldBe(2);
        names.Intersect(removed).ShouldBeEmpty();
    }

    [Test]
    public async Task AddReferenceAsync_AfterManyRemovals_ShouldStillFindAName()
    {
        // Arrange
        var (order, _, customerId) = await CreatePairAsync();
        await AddAndRemoveAsync(Cluster, order.GetPrimaryKey(), customerId, EntityDefinitionLimits.MaxReferencesPerEntity);

        // Act
        var result = await Gate(Cluster).AddAsync(order.GetPrimaryKey(), Add(customerId, "Customer"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
    }

    [Test]
    public async Task AddReferenceAsync_WhenCutNamesRepeat_ShouldStillFindAFreeNumber()
    {
        // Arrange
        var (order, _, customerId) = await CreatePairAsync();
        var name = new string('a', EntityDefinitionLimits.SchemaNameMaxLength);
        var command = Add(customerId, name);
        foreach (var number in Enumerable.Range(2, 9))
        {
            await AddOldSideAsync(order, customerId, $"{name[..(62 - $"{number}".Length)]}{number}Id");
        }

        await Gate(Cluster).AddAsync(order.GetPrimaryKey(), command);

        // Act
        var result = await Gate(Cluster).AddAsync(order.GetPrimaryKey(), command);

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        (await ReadNamesAsync(order)).ShouldContain($"{name[..60]}11Id");
    }

    private static async Task AddNumberedSidesAsync(
        IEntityDefinitionGrain order, Guid customerId, string prefix, int count)
    {
        foreach (var number in Enumerable.Range(10, count))
        {
            await AddOldSideAsync(order, customerId, $"{prefix}{number}");
        }
    }

    private static async Task AddAndRemoveAsync(TestCluster cluster, Guid orderId, Guid customerId, int times)
    {
        foreach (var _ in Enumerable.Range(0, times))
        {
            var added = await Gate(cluster).AddAsync(orderId, Add(customerId, "Customer"));
            await RemoveAsync(cluster, orderId, added.Entity!.References[0].SchemaName);
        }
    }

    private async Task<(IEntityDefinitionGrain Order, IEntityDefinitionGrain Customer, Guid CustomerId)> CreatePairAsync()
    {
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        return (order, customer, customerId);
    }
}