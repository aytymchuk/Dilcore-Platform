using Orleans.TestingHost;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>A rejected field is named by its place in the tree that was sent.</summary>
[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainFieldErrorTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [Test]
    public async Task CreateAsync_NestedDuplicate_ShouldSayWhere()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var command = EntityDefinitionGrainCommands.Create(fields: [Group(Text("City"), Text("City"))]);

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.ErrorPath.ShouldBe("fields[0].fields[1]");
    }

    [Test]
    public async Task CreateAsync_NestedNameThatCannotBeGenerated_ShouldSayWhere()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var command = EntityDefinitionGrainCommands.Create(fields: [Group(Text("Замовлення"))]);

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorPath.ShouldBe("fields[0].fields[0]");
    }

    [Test]
    public async Task UpdateAsync_NestedNameThatCannotBeGenerated_ShouldSayWhere()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var created = await grain.CreateAsync(EntityDefinitionGrainCommands.Create());
        var command = new UpdateEntityDefinitionGrainCommand
        {
            ETag = created.Entity!.ETag,
            Fields = [Text("Name"), Group(Text("Замовлення"))]
        };

        // Act
        var result = await grain.UpdateAsync(command);

        // Assert
        result.ErrorPath.ShouldBe("fields[1].fields[0]");
    }

    private static FieldDefinitionGrainDto Text(string displayName) =>
        FieldDefinitionGrainDtoFactory.Create(string.Empty, displayName, "String");

    private static FieldDefinitionGrainDto Group(params FieldDefinitionGrainDto[] fields) =>
        FieldDefinitionGrainDtoFactory.Create(string.Empty, "Address", "Object", fields);
}