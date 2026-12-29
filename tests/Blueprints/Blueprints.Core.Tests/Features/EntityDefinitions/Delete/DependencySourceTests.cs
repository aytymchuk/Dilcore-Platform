using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Delete;

public class DependencySourceTests
{
    private readonly EntityDefinition _customer = new() { Id = Guid.CreateVersion7(), DisplayName = "Customer" };
    private Mock<IEntityDefinitionRepository> _repository = null!;

    [SetUp]
    public void Setup() => _repository = new Mock<IEntityDefinitionRepository>();

    [Test]
    public async Task FindAsync_BasedOnEntities_ShouldListThemByName()
    {
        // Arrange
        SetupDerived(Result.Ok<IReadOnlyList<EntityDefinition>>([Named("Vip"), Named("Guest")]));

        // Act
        var result = await new BasedOnDependencySource(_repository.Object)
            .FindAsync(_customer, CancellationToken.None);

        // Assert
        result.Value.Select(NameOf).ShouldBe(["Guest", "Vip"]);
    }

    [Test]
    public async Task FindAsync_WhenDerivedReadFails_ShouldReturnTheFailure()
    {
        // Arrange
        SetupDerived(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

        // Act
        var result = await new BasedOnDependencySource(_repository.Object)
            .FindAsync(_customer, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task FindAsync_Relationships_ShouldListTheOnesWithOtherEntities()
    {
        // Arrange
        var order = Named("Order");
        var entity = WithSides(Side("orders", order.Id), Side("self", _customer.Id));
        SetupRelated(Result.Ok<IReadOnlyList<EntityDefinition>>([order]));

        // Act
        var result = await FindRelationshipsAsync(entity);

        // Assert
        var blocker = result.Value.ShouldHaveSingleItem();
        blocker.Id.ShouldBe(entity.IdOf(entity.References[0]));
        blocker.RelatedId.ShouldBe(order.Id);
        blocker.RelatedName.ShouldBe("Order");
        blocker.Name.ShouldBe("Order");
    }

    [Test]
    public async Task FindAsync_OnlyRelatedToItself_ShouldFindNothing()
    {
        // Arrange
        var entity = WithSides(Side("self", _customer.Id));

        // Act
        var result = await FindRelationshipsAsync(entity);

        // Assert
        result.Value.ShouldBeEmpty();
    }

    [Test]
    public async Task FindAsync_WhenRelatedReadFails_ShouldReturnTheFailure()
    {
        // Arrange
        SetupRelated(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

        // Act
        var result = await FindRelationshipsAsync(WithSides(Side("orders", Guid.CreateVersion7())));

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    private Task<Result<IReadOnlyList<Blocker>>> FindRelationshipsAsync(EntityDefinition entity) =>
        new RelationshipDependencySource(_repository.Object).FindAsync(entity, CancellationToken.None);

    private EntityDefinition WithSides(params EntityReference[] sides) => _customer.WithReferences(sides);

    private void SetupDerived(Result<IReadOnlyList<EntityDefinition>> answer) =>
        _repository
            .Setup(x => x.GetByExtendsEntityIdAsync(_customer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private void SetupRelated(Result<IReadOnlyList<EntityDefinition>> answer) =>
        _repository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private static EntityDefinition Named(string name) => new() { Id = Guid.CreateVersion7(), DisplayName = name };

    private static EntityReference Side(string schemaName, Guid relatedId) => new()
    {
        SchemaName = schemaName,
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = relatedId,
        RelatedEntitySchemaName = "related"
    };

    private static string NameOf(Blocker blocker) => blocker.Name;
}