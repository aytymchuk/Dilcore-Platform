using Orleans.TestingHost;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainFieldSafetyTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task CreateAsync_SameNameOnDifferentLevels_ShouldSucceed()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var fields = new[] { Group("Billing address", Text("City")), Group("Shipping address", Text("City")) };

        // Act
        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(fields: fields));

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
    }

    [Test]
    public async Task CreateAsync_FieldNamedAsItsEntity_ShouldSucceed()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var command = EntityDefinitionGrainCommands.Create(displayName: "Price", fields: [Text("Price")]);

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
    }

    [Test]
    public async Task UpdateAsync_RemovedFieldNameReused_ShouldGetTheNextNumber()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"));
        await UpdateAsync(grain);

        // Act
        var result = await UpdateAsync(grain, Text("Price"));

        // Assert
        Names(result).ShouldBe(["price2"]);
    }

    [Test]
    public async Task UpdateAsync_NumberedFieldSentWithoutItsSchemaName_ShouldStayTheSameField()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"));
        await UpdateAsync(grain);
        await UpdateAsync(grain, Text("Price"));

        // Act
        var result = await UpdateAsync(grain, Text("Price"));

        // Assert
        Names(result).ShouldBe(["price2"]);
    }

    [Test]
    public async Task UpdateAsync_NextNumberTakenByAnotherField_ShouldSkipIt()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"), Text("Price2"));
        await UpdateAsync(grain, Saved("price2", "Price2"));

        // Act
        var result = await UpdateAsync(grain, Saved("price2", "Price2"), Text("Price"));

        // Assert
        Names(result).ShouldBe(["price2", "price3"]);
    }

    [Test]
    public async Task UpdateAsync_RemovedNestedFieldNameReused_ShouldGetTheNextNumber()
    {
        // Arrange
        var grain = await CreateAsync(Group("Address", Text("City"), Text("Street")));
        await UpdateAsync(grain, Saved("address", "Address", Saved("street", "Street")));

        // Act
        var result = await UpdateAsync(grain, Saved("address", "Address", Saved("street", "Street"), Text("City")));

        // Assert
        NestedNames(result).ShouldBe(["street", "city2"]);
    }

    [Test]
    public async Task UpdateAsync_RetiredNameAskedForDirectly_ShouldBeRejected()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"));
        await UpdateAsync(grain);

        // Act
        var result = await UpdateAsync(grain, Saved("price", "Price"));

        // Assert
        result.ErrorMessage.ShouldNotBeNull().ShouldContain("removed field");
    }

    [Test]
    public async Task UpdateAsync_ChangedType_ShouldBeRejected()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"));

        // Act
        var result = await UpdateAsync(grain, Saved("price", "Price") with { Type = "Number" });

        // Assert
        result.ErrorMessage.ShouldNotBeNull().ShouldContain("Remove the field and add a new one");
    }

    [Test]
    public async Task UpdateAsync_NestedFieldTurnedIntoAGroup_ShouldBeRejected()
    {
        // Arrange
        var grain = await CreateAsync(Group("Address", Text("City")));
        var city = Saved("city", "City", Text("Name"));

        // Act
        var result = await UpdateAsync(grain, Saved("address", "Address", city));

        // Assert
        result.ErrorMessage.ShouldNotBeNull().ShouldContain("Remove the field and add a new one");
    }

    [Test]
    public async Task UpdateAsync_NewValidSchemaName_ShouldBeKept()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"));

        // Act
        var result = await UpdateAsync(grain, Saved("price", "Price"), Saved("orderNumber", "Order number"));

        // Assert
        Names(result).ShouldBe(["price", "orderNumber"]);
    }

    [Test]
    public async Task UpdateAsync_WithoutFields_ShouldKeepThem()
    {
        // Arrange
        var grain = await CreateAsync(Text("Price"));
        var command = new UpdateEntityDefinitionGrainCommand { ETag = await ETagAsync(grain), Fields = null };

        // Act
        var result = await grain.UpdateAsync(command);

        // Assert
        Names(result).ShouldBe(["price"]);
    }

    private async Task<IEntityDefinitionGrain> CreateAsync(params FieldDefinitionGrainDto[] fields)
    {
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var result = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(fields: fields));
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        return grain;
    }

    private static async Task<EntityDefinitionGrainResult> UpdateAsync(
        IEntityDefinitionGrain grain,
        params FieldDefinitionGrainDto[] fields) =>
        await grain.UpdateAsync(new UpdateEntityDefinitionGrainCommand { ETag = await ETagAsync(grain), Fields = fields });

    private static Task<long> ETagAsync(IEntityDefinitionGrain grain) => RelationshipTextRequests.ETagAsync(grain);

    private static FieldDefinitionGrainDto Text(string displayName) =>
        FieldDefinitionGrainDtoFactory.Create(string.Empty, displayName, "String");

    private static FieldDefinitionGrainDto Group(string displayName, params FieldDefinitionGrainDto[] fields) =>
        FieldDefinitionGrainDtoFactory.Create(string.Empty, displayName, "Object", fields);

    private static FieldDefinitionGrainDto Saved(
        string schemaName,
        string displayName,
        params FieldDefinitionGrainDto[] fields) =>
        FieldDefinitionGrainDtoFactory.Create(
            schemaName, displayName, fields.Length == 0 ? "String" : "Object", fields.Length == 0 ? null : fields);

    private static string[] Names(EntityDefinitionGrainResult result)
    {
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        return result.Entity!.Fields.Select(NameOf).ToArray();
    }

    private static string[] NestedNames(EntityDefinitionGrainResult result)
    {
        result.IsSuccess.ShouldBeTrue(result.ErrorMessage);
        return result.Entity!.Fields[0].Fields!.Select(NameOf).ToArray();
    }

    private static string NameOf(FieldDefinitionGrainDto field) => field.SchemaName;
}