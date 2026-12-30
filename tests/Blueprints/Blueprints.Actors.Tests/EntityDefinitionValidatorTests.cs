using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

public class EntityDefinitionValidatorTests
{
    [Test]
    public void ValidateFields_WhenNull_ShouldReturnError()
    {
        // Act
        var result = EntityDefinitionValidator.ValidateFields(null);

        // Assert
        result.ShouldBe(new FieldError("fields", "Fields must not be null."));
    }

    [Test]
    public void ValidateFields_WhenEmpty_ShouldReturnNull()
    {
        // Act
        var result = EntityDefinitionValidator.ValidateFields([]);

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void ValidateFields_WhenInvalidFieldType_ShouldReturnError()
    {
        // Act
        var fields = new[] { Field("bad", "Bad", "InvalidType") };
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain("is not valid");
    }

    [Test]
    public void ValidateFields_WhenObjectFieldHasNoNestedFields_ShouldReturnError()
    {
        // Act
        var fields = new[] { Field("address", "Address", "Object") };
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain("must contain at least one nested field");
    }

    [Test]
    public void ValidateFields_WhenObjectFieldHasEmptyNestedFields_ShouldReturnError()
    {
        // Act
        var fields = new[] { Field("address", "Address", "Object", []) };
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain("must contain at least one nested field");
    }

    [Test]
    public void ValidateFields_WhenArrayFieldHasNoNestedFields_ShouldReturnError()
    {
        // Act
        var fields = new[] { Field("items", "Items", "Array", []) };
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain("must contain at least one nested field");
    }

    [Test]
    public void ValidateFields_WhenPrimitiveFieldHasNestedFields_ShouldReturnError()
    {
        // Act
        var fields = new[] { Field("name", "Name", "String", [Field("nested", "Nested")]) };
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain("must not have nested fields");
    }

    [Test]
    public void ValidateFields_WhenTooManyTopLevelFields_ShouldReturnError()
    {
        // Arrange
        var fields = FieldDefinitionGrainDtoFactory.StringFields(
            EntityDefinitionLimits.MaxTopLevelFields + 1,
            "field",
            "Field");

        // Act
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain($"Must not have more than {EntityDefinitionLimits.MaxTopLevelFields} fields");
    }

    [Test]
    public void ValidateFields_WhenTooManyNestedFields_ShouldReturnError()
    {
        // Act
        var result = EntityDefinitionValidator.ValidateFields(EntityDefinitionValidatorTestData.TooManyNestedFields());

        // Assert
        result!.Message.ShouldContain($"Must not have more than {EntityDefinitionLimits.MaxFieldsPerLevel} fields");
    }

    [Test]
    public void ValidateFields_WhenNestingDepthExceeded_ShouldReturnError()
    {
        // Act
        var fields = new[] { EntityDefinitionValidatorTestData.BuildNested(1) };
        var result = EntityDefinitionValidator.ValidateFields(fields);

        // Assert
        result!.Message.ShouldContain($"Field nesting depth must not exceed {EntityDefinitionLimits.MaxNestingDepth} levels");
    }

    [Test]
    public void ValidateFields_WhenValidStructure_ShouldReturnNull()
    {
        // Act
        var result = EntityDefinitionValidator.ValidateFields(EntityDefinitionValidatorTestData.ValidAddress());

        // Assert
        result.ShouldBeNull();
    }

    private static FieldDefinitionGrainDto Field(
        string schemaName,
        string displayName,
        string type = "String",
        FieldDefinitionGrainDto[]? fields = null) =>
        FieldDefinitionGrainDtoFactory.Create(schemaName, displayName, type, fields);
}