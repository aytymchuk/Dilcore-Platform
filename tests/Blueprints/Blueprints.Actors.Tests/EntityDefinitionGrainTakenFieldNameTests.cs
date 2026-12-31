using Orleans.TestingHost;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>A new top-level field cannot take a name that a base, or an entity based on this one, has.</summary>
[TestFixture]
[NonParallelizable]
public class EntityDefinitionGrainTakenFieldNameTests
{
    private ClusterFixture _fixture = null!;
    private TestCluster Cluster => _fixture.Cluster;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _fixture = new ClusterFixture();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _fixture.Dispose();

    [TestCase("email", "Mail")]
    [TestCase("", "Email")]
    [TestCase("EMAIL", "Mail")]
    public async Task CreateAsync_InheritedName_ShouldRefuseAtTheSchemaName(string schemaName, string displayName)
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var command = CreateBasedOnContact(Text("Name"), Text(displayName, schemaName));

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorPath.ShouldBe("fields[1].schemaName");
        result.ErrorMessage.ShouldBe("\"Contact\" already has a field with the schema name \"email\".");
    }

    [Test]
    public async Task CreateAsync_NestedInheritedName_ShouldBeAccepted()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var group = FieldDefinitionGrainDtoFactory.Create(string.Empty, "Address", "Object", [Text("Email")]);
        var command = CreateBasedOnContact(group);

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task UpdateAsync_NameOfADerivedEntity_ShouldNameThatEntity()
    {
        // Arrange
        var (grain, eTag) = await CreateAsync(Text("Name"));
        var command = Update(eTag, [Text("Name"), Text("Email")], Derived("email", "Person"));

        // Act
        var result = await grain.UpdateAsync(command);

        // Assert
        result.ErrorPath.ShouldBe("fields[1].schemaName");
        result.ErrorMessage.ShouldBe(
            "\"Person\", which is based on this entity, already has a field with the schema name \"email\".");
        (await grain.GetAsync())!.Fields.Length.ShouldBe(1);
    }

    [Test]
    public async Task UpdateAsync_NameTheEntityAlreadyHas_ShouldStaySaveable()
    {
        // Arrange
        var (grain, eTag) = await CreateAsync(Text("Email"));
        var command = Update(eTag, [Text("Email", "email"), Text("Name")], Inherited("email", "Contact"));

        // Act
        var result = await grain.UpdateAsync(command);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private static CreateEntityDefinitionGrainCommand CreateBasedOnContact(params FieldDefinitionGrainDto[] fields)
    {
        var command = EntityDefinitionGrainCommands.Create(fields: fields);
        return command with { TakenFieldNames = [Inherited("email", "Contact")] };
    }

    private async Task<(IEntityDefinitionGrain Grain, long ETag)> CreateAsync(FieldDefinitionGrainDto field)
    {
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var created = await grain.CreateAsync(EntityDefinitionGrainCommands.Create(fields: [field]));
        return (grain, created.Entity!.ETag);
    }

    private static UpdateEntityDefinitionGrainCommand Update(
        long eTag, FieldDefinitionGrainDto[] fields, TakenFieldName taken) =>
        new() { ETag = eTag, Fields = fields, TakenFieldNames = [taken] };

    [Test]
    public async Task CreateAsync_RetiredInheritedName_ShouldRefuseWithRemovedFieldMessage()
    {
        // Arrange
        var grain = EntityDefinitionGrainSetup.GetGrain(Cluster);
        var command = EntityDefinitionGrainCommands.Create(fields: [Text("Email")]) with
        {
            TakenFieldNames = [RetiredInherited("email", "Contact")]
        };

        // Act
        var result = await grain.CreateAsync(command);

        // Assert
        result.ErrorCode.ShouldBe(EntityDefinitionGrainResult.ValidationErrorCode);
        result.ErrorPath.ShouldBe("fields[0].schemaName");
        result.ErrorMessage.ShouldBe(
            "\"Contact\" already used and removed a field with the schema name \"email\".");
    }

    [Test]
    public async Task UpdateAsync_RetiredNameOfADerivedEntity_ShouldNameThatEntity()
    {
        // Arrange
        var (grain, eTag) = await CreateAsync(Text("Name"));
        var command = Update(eTag, [Text("Name"), Text("Email")], RetiredDerived("email", "Person"));

        // Act
        var result = await grain.UpdateAsync(command);

        // Assert
        result.ErrorPath.ShouldBe("fields[1].schemaName");
        result.ErrorMessage.ShouldBe(
            "\"Person\", which is based on this entity, already used and removed a field with the schema name \"email\".");
    }

    private static TakenFieldName Inherited(string schemaName, string owner) =>
        new() { SchemaName = schemaName, OwnerDisplayName = owner };

    private static TakenFieldName Derived(string schemaName, string owner) =>
        new() { SchemaName = schemaName, OwnerDisplayName = owner, IsOwnerDerived = true };

    private static TakenFieldName RetiredInherited(string schemaName, string owner) =>
        new() { SchemaName = schemaName, OwnerDisplayName = owner, IsRetired = true };

    private static TakenFieldName RetiredDerived(string schemaName, string owner) =>
        new() { SchemaName = schemaName, OwnerDisplayName = owner, IsOwnerDerived = true, IsRetired = true };

    private static FieldDefinitionGrainDto Text(string displayName, string schemaName = "") =>
        FieldDefinitionGrainDtoFactory.Create(schemaName, displayName, "String");
}