using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions;

[TestFixture]
public class RelationshipDescriberTests
{
    private Mock<IEntityDefinitionRepository> _repository = null!;
    private RelationshipDescriber _sut = null!;

    [SetUp]
    public void Setup()
    {
        _repository = new Mock<IEntityDefinitionRepository>();
        _sut = new RelationshipDescriber(_repository.Object);
    }

    [Test]
    public async Task DescribeAsync_ShouldAddTheOtherSide()
    {
        // Arrange
        var order = Entity("Order");
        var customer = Entity("Customer");
        order = order.WithReferences([Side("buyer", customer, "paidOrders") with { Name = "Buyer" }]);
        SetupRelated(customer.WithReferences(
            [Side("paidOrders", order, "buyer") with { Name = "Paid orders", Description = "Orders to pay" }]));

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        var side = result.Value.Single().References.Single();
        side.Name.ShouldBe("Buyer");
        side.Related!.EntityDisplayName.ShouldBe("Customer");
        side.Related.Name.ShouldBe("Paid orders");
        side.Related.Description.ShouldBe("Orders to pay");
    }

    [Test]
    public async Task DescribeAsync_OldRelationship_ShouldShowNamesOfTheEntities()
    {
        // Arrange
        var order = Entity("Order");
        var customer = Entity("Customer");
        order = order.WithReferences([Side("buyer", customer, null)]);
        SetupRelated(customer.WithReferences([Side("order", order, null)]));

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        var side = result.Value.Single().References.Single();
        side.Name.ShouldBe("Customer");
        side.Related!.Name.ShouldBe("Order");
        side.ReverseSchemaName.ShouldBe("order");
    }

    [Test]
    public async Task DescribeAsync_OnItself_ShouldTakeTheOtherEntryWithoutReading()
    {
        // Arrange
        var person = Entity("Person");
        person = person.WithReferences(
            [Side("manager", person, "reports") with { Name = "Manager" }, Side("reports", person, "manager")]);

        // Act
        var result = await _sut.DescribeAsync([person], CancellationToken.None);

        // Assert
        var sides = result.Value.Single().References;
        sides[1].Related!.Name.ShouldBe("Manager");
        sides[0].Related!.Name.ShouldBe("Person");
        _repository.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DescribeAsync_WhenRelatedEntityIsGone_ShouldFallBackToItsSchemaName()
    {
        // Arrange
        var order = Entity("Order");
        order = order.WithReferences([Side("buyer", Entity("Customer"), null)]);
        SetupRelated();

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        var side = result.Value.Single().References.Single();
        side.Name.ShouldBe("customer");
        side.Related.ShouldBeNull();
    }

    private void SetupRelated(params EntityDefinition[] related)
    {
        _repository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<EntityDefinition>>(related));
    }

    private static EntityDefinition Entity(string displayName) =>
        new() { Id = Guid.CreateVersion7(), DisplayName = displayName };

    private static EntityReference Side(string schemaName, EntityDefinition related, string? reverseSchemaName) => new()
    {
        SchemaName = schemaName,
        ReferenceType = EntityReferenceType.OneToOne,
        RelatedEntityDefinitionId = related.Id,
        RelatedEntitySchemaName = related.SchemaName,
        ReverseSchemaName = reverseSchemaName
    };
}