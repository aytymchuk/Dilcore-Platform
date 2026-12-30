using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions;

[TestFixture]
public class RelationshipDescriberLeadsToTests
{
    private readonly Dictionary<Guid, EntityDefinition> _stored = [];
    private Mock<IEntityDefinitionRepository> _repository = null!;
    private RelationshipDescriber _sut = null!;

    [SetUp]
    public void Setup()
    {
        _stored.Clear();
        _repository = new Mock<IEntityDefinitionRepository>();
        _repository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns<IReadOnlyCollection<Guid>, CancellationToken>(FindStoredAsync);
        _sut = new RelationshipDescriber(_repository.Object);
    }

    [Test]
    public async Task DescribeAsync_EntityInBetween_ShouldNameTheFarEntityOnBothSides()
    {
        // Arrange
        var (order, link, product) = OrderAndProduct();
        Store(order, link, product);

        // Act
        var result = await _sut.DescribeAsync([order, product], CancellationToken.None);

        // Assert
        LeadsToOf(result.Value[0]).ShouldBe(new LinkedEntity(product.Id, "Product"));
        LeadsToOf(result.Value[1]).ShouldBe(new LinkedEntity(order.Id, "Order"));
        VerifyReads(1);
    }

    [Test]
    public async Task DescribeAsync_FarEntityNotLoaded_ShouldReadOnceMore()
    {
        // Arrange
        var (order, link, product) = OrderAndProduct();
        Store(link, product);

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        LeadsToOf(result.Value[0]).ShouldBe(new LinkedEntity(product.Id, "Product"));
        VerifyReads(2);
    }

    [Test]
    public async Task DescribeAsync_TheEntityInBetweenItself_ShouldLeadNowhere()
    {
        // Arrange
        var (order, link, product) = OrderAndProduct();
        Store(order, product);

        // Act
        var result = await _sut.DescribeAsync([link], CancellationToken.None);

        // Assert
        result.Value[0].References.Select(LeadsTo).ShouldBe([null, null]);
        VerifyReads(1);
    }

    [Test]
    public async Task DescribeAsync_ManyToManyWithItself_ShouldLeadBackToTheEntity()
    {
        // Arrange
        var product = Entity("Product");
        var link = Entity("Product link").WithReferences(
            [Side("first", product, "links", ManyToOne), Side("second", product, "listedBy", ManyToOne)]);
        product = product.WithReferences(
            [Side("links", link, "first", OneToMany), Side("listedBy", link, "second", OneToMany)]);
        Store(link);

        // Act
        var result = await _sut.DescribeAsync([product], CancellationToken.None);

        // Assert
        var expected = new LinkedEntity(product.Id, "Product");
        result.Value[0].References.Select(LeadsTo).ShouldBe([expected, expected]);
        VerifyReads(1);
    }

    [Test]
    public async Task DescribeAsync_ThreeReferences_ShouldNotBeInBetween()
    {
        // Arrange
        var (order, link, product) = OrderAndProduct();
        Store(link.WithReferences([.. link.References, Side("other", Entity("Other"), null, ManyToOne)]), product);

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        LeadsToOf(result.Value[0]).ShouldBeNull();
        VerifyReads(1);
    }

    [Test]
    public async Task DescribeAsync_OneReferenceThatIsNotManyToOne_ShouldNotBeInBetween()
    {
        // Arrange
        var (order, link, product) = OrderAndProduct();
        var other = link.References[1] with { ReferenceType = EntityReferenceType.OneToOne };
        Store(link.WithReferences([link.References[0], other]), product);

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        LeadsToOf(result.Value[0]).ShouldBeNull();
    }

    [Test]
    public async Task DescribeAsync_FarEntityIsGone_ShouldLeadNowhere()
    {
        // Arrange
        var (order, link, _) = OrderAndProduct();
        Store(link);

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        LeadsToOf(result.Value[0]).ShouldBeNull();
    }

    [Test]
    public async Task DescribeAsync_WhenFarEntitiesCannotBeRead_ShouldFail()
    {
        // Arrange
        var (order, link, _) = OrderAndProduct();
        _repository
            .SetupSequence(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<EntityDefinition>>([link]))
            .ReturnsAsync(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

        // Act
        var result = await _sut.DescribeAsync([order], CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    private const EntityReferenceType ManyToOne = EntityReferenceType.ManyToOne;

    private const EntityReferenceType OneToMany = EntityReferenceType.OneToMany;

    private static (EntityDefinition Order, EntityDefinition Link, EntityDefinition Product) OrderAndProduct()
    {
        var order = Entity("Order");
        var product = Entity("Product");
        var link = Entity("Order product").WithReferences(
            [Side("order", order, "lines", ManyToOne), Side("product", product, "orders", ManyToOne)]);

        return (
            order.WithReferences([Side("lines", link, "order", OneToMany)]),
            link,
            product.WithReferences([Side("orders", link, "product", OneToMany)]));
    }

    private void Store(params EntityDefinition[] entities)
    {
        foreach (var entity in entities)
        {
            _stored[entity.Id] = entity;
        }
    }

    private Task<Result<IReadOnlyList<EntityDefinition>>> FindStoredAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken _)
    {
        var found = _stored.Values.Where(entity => ids.Contains(entity.Id)).ToList();
        return Task.FromResult(Result.Ok<IReadOnlyList<EntityDefinition>>(found));
    }

    private void VerifyReads(int times) => _repository.Verify(
        x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()),
        Times.Exactly(times));

    private static LinkedEntity? LeadsTo(EntityReference side) => side.Related?.LeadsTo;

    private static LinkedEntity? LeadsToOf(EntityDefinition entity) => LeadsTo(entity.References.Single());

    private static EntityDefinition Entity(string displayName) =>
        new() { Id = Guid.CreateVersion7(), DisplayName = displayName };

    private static EntityReference Side(
        string schemaName, EntityDefinition related, string? reverseSchemaName, EntityReferenceType type) => new()
        {
            SchemaName = schemaName,
            ReferenceType = type,
            RelatedEntityDefinitionId = related.Id,
            RelatedEntitySchemaName = related.SchemaName,
            ReverseSchemaName = reverseSchemaName
        };
}