using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

public class EntityDefinitionValidatorTests
{
    [Test]
    public void ValidateFields_WhenNull_ShouldReturnError()
    {
        var result = EntityDefinitionValidator.ValidateFields(null);

        result.ShouldBe("Fields must not be null.");
    }

    [Test]
    public void ValidateFields_WhenEmpty_ShouldReturnNull()
    {
        var result = EntityDefinitionValidator.ValidateFields([]);

        result.ShouldBeNull();
    }

    [Test]
    public void ValidateFields_WhenInvalidFieldType_ShouldReturnError()
    {
        var fields = new[] { Field("bad", "Bad", "InvalidType") };

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain("is not valid");
    }

    [Test]
    public void ValidateFields_WhenObjectFieldHasNoNestedFields_ShouldReturnError()
    {
        var fields = new[] { Field("address", "Address", "Object") };

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain("must contain at least one nested field");
    }

    [Test]
    public void ValidateFields_WhenObjectFieldHasEmptyNestedFields_ShouldReturnError()
    {
        var fields = new[] { Field("address", "Address", "Object", []) };

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain("must contain at least one nested field");
    }

    [Test]
    public void ValidateFields_WhenArrayFieldHasNoNestedFields_ShouldReturnError()
    {
        var fields = new[] { Field("items", "Items", "Array", []) };

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain("must contain at least one nested field");
    }

    [Test]
    public void ValidateFields_WhenPrimitiveFieldHasNestedFields_ShouldReturnError()
    {
        var fields = new[] { Field("name", "Name", "String", [Field("nested", "Nested")]) };

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain("must not have nested fields");
    }

    [Test]
    public void ValidateFields_WhenTooManyTopLevelFields_ShouldReturnError()
    {
        var fields = FieldDefinitionGrainDtoFactory.StringFields(
            EntityDefinitionLimits.MaxTopLevelFields + 1,
            "field",
            "Field");

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain($"Must not have more than {EntityDefinitionLimits.MaxTopLevelFields} fields");
    }

    [Test]
    public void ValidateFields_WhenTooManyNestedFields_ShouldReturnError()
    {
        var result = EntityDefinitionValidator.ValidateFields(EntityDefinitionValidatorTestData.TooManyNestedFields());

        result.ShouldContain($"Must not have more than {EntityDefinitionLimits.MaxFieldsPerLevel} fields");
    }

    [Test]
    public void ValidateFields_WhenNestingDepthExceeded_ShouldReturnError()
    {
        var fields = new[] { EntityDefinitionValidatorTestData.BuildNested(1) };

        var result = EntityDefinitionValidator.ValidateFields(fields);

        result.ShouldContain($"Field nesting depth must not exceed {EntityDefinitionLimits.MaxNestingDepth} levels");
    }

    [Test]
    public void ValidateFields_WhenValidStructure_ShouldReturnNull()
    {
        var result = EntityDefinitionValidator.ValidateFields(EntityDefinitionValidatorTestData.ValidAddress());

        result.ShouldBeNull();
    }

    private static FieldDefinitionGrainDto Field(
        string schemaName,
        string displayName,
        string type = "String",
        FieldDefinitionGrainDto[]? fields = null) =>
        FieldDefinitionGrainDtoFactory.Create(schemaName, displayName, type, fields);
}
