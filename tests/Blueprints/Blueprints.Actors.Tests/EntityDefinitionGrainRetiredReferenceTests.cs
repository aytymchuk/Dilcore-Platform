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
        await order.AddReferenceAsync(Add(customerId, "Customer"));
        await RemoveAsync(order, "orderCustomer");

        // Act
        await order.AddReferenceAsync(Add(customerId, "Customer"));

        // Assert
        (await ReadNamesAsync(order)).ShouldBe(["orderCustomer2"]);
        (await ReadNamesAsync(customer)).ShouldBe(["order2"]);
    }

    [TestCase("buyer", null)]
    [TestCase("other", "paidOrders")]
    public async Task AddReferenceAsync_RetiredNameAskedForDirectly_ShouldBeRejected(string name, string? reverseName)
    {
        // Arrange
        var (order, customer, customerId) = await CreatePairAsync();
        await order.AddReferenceAsync(Add(customerId, "Customer", "buyer").Named());
        await RemoveAsync(order, "buyer");

        // Act
        var command = Add(customerId, "Customer", name) with { RequestedReverseSchemaName = reverseName };
        var result = await order.AddReferenceAsync(command);

        // Assert
        result.ErrorMessage.ShouldNotBeNull().ShouldContain("removed relationship");
        (await ReadNamesAsync(order)).ShouldBeEmpty();
        (await ReadNamesAsync(customer)).ShouldBeEmpty();
    }

    [Test]
    public async Task AddReferenceAsync_ToItselfAfterRemoval_ShouldNotUseTheNamesAgain()
    {
        // Arrange
        var (person, personId) = await CreateEntityAsync(Cluster, "Person");
        await person.AddReferenceAsync(Add(personId, "Person"));
        var removed = await ReadNamesAsync(person);
        await RemoveAsync(person, removed[0]);

        // Act
        await person.AddReferenceAsync(Add(personId, "Person"));

        // Assert
        (await ReadNamesAsync(person)).Intersect(removed).ShouldBeEmpty();
    }

    [Test]
    public async Task AddReferenceAsync_AfterManyRemovals_ShouldStillFindAName()
    {
        // Arrange
        var (order, _, customerId) = await CreatePairAsync();
        await AddAndRemoveAsync(order, customerId, EntityDefinitionLimits.MaxReferencesPerEntity);

        // Act
        var result = await order.AddReferenceAsync(Add(customerId, "Customer"));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
    }

    private static async Task AddAndRemoveAsync(IEntityDefinitionGrain order, Guid customerId, int times)
    {
        foreach (var _ in Enumerable.Range(0, times))
        {
            var added = await order.AddReferenceAsync(Add(customerId, "Customer"));
            await RemoveAsync(order, added.Entity!.References[0].SchemaName);
        }
    }

    private async Task<(IEntityDefinitionGrain Order, IEntityDefinitionGrain Customer, Guid CustomerId)> CreatePairAsync()
    {
        var (order, _) = await CreateEntityAsync(Cluster, "Order");
        var (customer, customerId) = await CreateEntityAsync(Cluster, "Customer");
        return (order, customer, customerId);
    }
}