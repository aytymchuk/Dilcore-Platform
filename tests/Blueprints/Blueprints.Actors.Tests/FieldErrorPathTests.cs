using Dilcore.Blueprints.Domain;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

public class FieldErrorPathTests
{
    [Test]
    public void ValidateFields_WhenANestedGroupIsEmpty_ShouldPointAtIt()
    {
        // Arrange
        var fields = new[] { Text("a"), Group("b", Text("c"), Group("d")) };

        // Act
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Path.ShouldBe("fields[1].fields[1]");
    }

    [Test]
    public void ValidateFields_WhenTooManyTopLevelFields_ShouldPointAtTheList()
    {
        // Arrange
        var count = EntityDefinitionLimits.MaxTopLevelFields + 1;
        var fields = FieldDefinitionGrainDtoFactory.StringFields(count, "field", "Field");

        // Act
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Path.ShouldBe("fields");
    }

    [Test]
    public void ValidateFields_WhenTooManyNestedFields_ShouldPointAtTheNestedList()
    {
        // Act
        var result = EntityDefinitionValidator.ValidateFields(EntityDefinitionValidatorTestData.TooManyNestedFields());

        // Assert
        result!.Path.ShouldBe("fields[0].fields");
    }

    [Test]
    public void ValidateSchemaNames_WhenNestedDuplicate_ShouldPointAtTheSecondOne()
    {
        // Arrange
        var fields = new[] { Text("x"), Group("g", Text("a"), Text("b"), Text("A")) };

        // Act
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result!.Path.ShouldBe("fields[1].fields[2]");
    }

    [Test]
    public void ValidateSchemaNames_WhenNestedReservedName_ShouldPointAtIt()
    {
        // Arrange
        var fields = new[] { Group("g", Text("a"), Text("id")) };

        // Act
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result!.Path.ShouldBe("fields[0].fields[1]");
    }

    [Test]
    public void FindChangedType_WhenNestedTypeChanges_ShouldPointAtIt()
    {
        // Arrange
        var saved = new[] { Group("g", Text("a"), Text("b")) };
        var incoming = new[] { Group("g", Text("a"), Field("b", "Number")) };

        // Act
        var result = FieldSafetyRules.FindChangedType(incoming, saved);

        // Assert
        result!.Path.ShouldBe("fields[0].fields[1]");
    }

    [Test]
    public void FindRetiredName_WhenNestedNameWasRemoved_ShouldPointAtIt()
    {
        // Arrange
        var incoming = new[] { Text("x"), Group("g", Text("a")) };

        // Act
        var result = FieldSafetyRules.FindRetiredName(incoming, ["g.a"]);

        // Assert
        result!.Path.ShouldBe("fields[1].fields[0]");
    }

    [Test]
    public void GenerateSchemaNames_WhenNestedNameCannotBeGenerated_ShouldPointAtIt()
    {
        // Arrange
        var fields = new[] { Group("g", Text("a"), Unnamed("Замовлення")) };

        // Act & Assert
        var error = Should.Throw<FieldSchemaNameException>(Generate);
        error.Path.ShouldBe("fields[0].fields[1]");

        void Generate() => FieldSchemaProcessor.GenerateSchemaNames(fields);
    }

    [Test]
    public void MergeWithExisting_WhenNestedNameCannotBeGenerated_ShouldPointAtIt()
    {
        // Arrange
        var fields = new[] { Text("x"), Group("g", Unnamed("Замовлення")) };

        // Act & Assert
        var error = Should.Throw<FieldSchemaNameException>(Merge);
        error.Path.ShouldBe("fields[1].fields[0]");

        void Merge() => FieldSchemaProcessor.MergeWithExisting(fields, []);
    }

    private static FieldDefinitionGrainDto Field(string name, string type, params FieldDefinitionGrainDto[] fields) =>
        FieldDefinitionGrainDtoFactory.Create(name, name, type, fields.Length == 0 ? null : fields);

    private static FieldDefinitionGrainDto Text(string name) => Field(name, "String");

    private static FieldDefinitionGrainDto Group(string name, params FieldDefinitionGrainDto[] fields) =>
        Field(name, "Object", fields);

    private static FieldDefinitionGrainDto Unnamed(string displayName) =>
        FieldDefinitionGrainDtoFactory.Create(string.Empty, displayName, "String");
}