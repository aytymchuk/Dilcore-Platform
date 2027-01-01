using Dilcore.Tests.Common.Fixtures;
using Orleans.TestingHost;
using Shouldly;
using static Dilcore.Blueprints.Actors.Tests.EntityReferencePairs;
using static Dilcore.Blueprints.Actors.Tests.RelationshipTextRequests;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
public class EntityDefinitionGrainEntityInBetweenTests
{
    private BlueprintsClusterFixture<BlueprintStoreConfigurator> _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new BlueprintsClusterFixture<BlueprintStoreConfigurator>();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task CreateAsync_TwoReferencesToDifferentTargets_ShouldSaveBothSidesOfBoth()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (product, productId) = await CreateEntityAsync(Cluster, "Product");

        // Act
        var created = await CreateLinkAsync(Link(orderId, "order", "Lines"), Link(productId, "product", "Orders"));

        // Assert
        created.IsSuccess.ShouldBeTrue(created.ErrorMessage);
        created.Entity!.References.Select(TargetOf).ShouldBe([orderId, productId]);
        (await order.GetAsync())!.References.Single().Name.ShouldBe("Lines");
        (await product.GetAsync())!.References.Single().Name.ShouldBe("Orders");
    }

    [Test]
    public async Task CreateAsync_TwoReferencesToOneTargetWithoutNames_ShouldKeepBothSidesApart()
    {
        // Arrange
        var (product, productId) = await CreateEntityAsync(Cluster, "Product");

        // Act
        var created = await CreateLinkAsync(
            Parameter(productId, "ManyToOne"), Parameter(productId, "ManyToOne"));

        // Assert
        created.IsSuccess.ShouldBeTrue(created.ErrorMessage);
        var sides = (await product.GetAsync())!.References;
        sides.Select(SchemaNameOf).Distinct().Count().ShouldBe(2);
        created.Entity!.References.Select(ReverseSchemaNameOf).ShouldBe(sides.Select(SchemaNameOf));
    }

    [TestCase("Order", "Taken", EntityDefinitionGrainResult.NameTakenCode)]
    [TestCase("Product", "Links", EntityDefinitionGrainResult.RelatedNameTakenCode)]
    public async Task CreateAsync_WhenTheSecondReferenceIsRefused_ShouldSayWhichAndSaveNothing(
        string name, string reverseName, string code)
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (product, productId) = await CreateEntityAsync(Cluster, "Product");
        await Gate(Cluster).AddAsync(productId, Add(orderId, "Order") with { ReverseName = "Old", Name = "Links" });
        var second = Link(productId, name, reverseName);

        // Act
        var result = await CreateLinkAsync(Link(orderId, "Order", "Lines"), second);

        // Assert
        result.ErrorCode.ShouldBe(code);
        result.ErrorPath.ShouldBe("references[1]");
        (await order.GetAsync())!.References.Select(NameOf).ShouldBe(["Old"]);
        (await product.GetAsync())!.References.Select(NameOf).ShouldBe(["Links"]);
    }

    [Test]
    public async Task CreateAsync_WhenBothReferencesAreRefused_ShouldSpeakOfTheOneItNames()
    {
        // Arrange
        var (order, orderId) = await CreateEntityAsync(Cluster, "Order");
        var (product, productId) = await CreateEntityAsync(Cluster, "Product");
        await Gate(Cluster).AddAsync(productId, Add(orderId, "Order") with { ReverseName = "Old", Name = "Links" });

        // Act
        var result = await CreateLinkAsync(Link(orderId, "Order", "Old"), Link(productId, "Product", "Links"));

        // Assert
        result.ErrorPath.ShouldBe("references[0]");
        result.ErrorMessage!.ShouldContain("'Order'");
        result.ErrorMessage!.ShouldNotContain("'Product'");
        (await order.GetAsync())!.References.Select(NameOf).ShouldBe(["Old"]);
    }

    [Test]
    public async Task CreateAsync_WhenTheSecondTargetIsMissing_ShouldSayWhich()
    {
        // Arrange
        var (_, orderId) = await CreateEntityAsync(Cluster, "Order");

        // Act
        var result = await CreateLinkAsync(
            Link(orderId, "order", "Lines"), Link(Guid.CreateVersion7(), "product", "Orders"));

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorPath.ShouldBe("references[1]");
    }

    private Task<EntityDefinitionGrainResult> CreateLinkAsync(params EntityReferenceGrainParameter[] references) =>
        Gate(Cluster).CreateEntityAsync(
            Guid.CreateVersion7(),
            EntityDefinitionGrainCommands.Create(displayName: "Order product", references: references));

    private static EntityReferenceGrainParameter Link(Guid targetId, string name, string reverseName) =>
        Parameter(targetId, "ManyToOne") with { Name = name, ReverseName = reverseName };

    private static Guid TargetOf(EntityReferenceGrainDto reference) => reference.RelatedEntityDefinitionId;

    private static string? NameOf(EntityReferenceGrainDto reference) => reference.Name;
}