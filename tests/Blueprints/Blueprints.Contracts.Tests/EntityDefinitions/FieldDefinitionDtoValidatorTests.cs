using Shouldly;

namespace Dilcore.Blueprints.Contracts.Tests.EntityDefinitions;

public class FieldDefinitionDtoValidatorTests
{
    private FieldDefinitionDtoValidator _validator = null!;

    [SetUp]
    public void Setup()
    {
        _validator = new FieldDefinitionDtoValidator();
    }

    private static FieldDefinitionDto CreateValidFieldDto(string schemaName = "validName")
    {
        return new FieldDefinitionDto
        {
            SchemaName = schemaName,
            DisplayName = "Valid Field",
            Type = FieldDefinitionDto.TypeString
        };
    }

    [Test]
    public void GivenValidation_WhenFieldDtoIsValid_ThenShouldPass()
    {
        // Act
        var dto = CreateValidFieldDto();
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [TestCase("Замовлення")]
    [TestCase("订单")]
    [TestCase("٤٢")]
    public void GivenValidation_WhenDisplayNameIsInAnotherLanguage_ThenShouldPass(string displayName)
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.DisplayName = displayName;

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GivenValidation_WhenDisplayNameIsNullOrEmpty_ThenShouldHaveValidationError(string? displayName)
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.DisplayName = displayName!;

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Test]
    public void GivenValidation_WhenDisplayNameIsTooShort_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.DisplayName = "A";

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Test]
    public void GivenValidation_WhenDisplayNameExceedsMaxLength_ThenShouldHaveValidationError()
    {
        // Act
        var dto = CreateValidFieldDto();
        dto.DisplayName = new string('a', ValidationConstants.DisplayNameMaxLength + 1);
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Test]
    public void GivenValidation_WhenDisplayNameHasNoAlphanumeric_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.DisplayName = "!!!@@@";

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [TestCase("")]
    [TestCase("InvalidType")]
    [TestCase("unknown")]
    public void GivenValidation_WhenTypeIsInvalid_ThenShouldHaveValidationError(string type)
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.Type = type;

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Type");
    }

    [Test]
    public void GivenValidation_WhenObjectFieldHasNoNestedFields_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.Type = FieldDefinitionDto.TypeObject;
        dto.Fields = [];

        // Act
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Fields");
    }

    [Test]
    public void GivenValidation_WhenPrimitiveFieldHasNestedFields_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.Type = FieldDefinitionDto.TypeString;

        // Act
        dto.Fields = [CreateValidFieldDto("nested")];
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Fields");
    }

    [Test]
    public void GivenValidation_WhenNestingDepthExceedsLimit_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = CreateValidFieldDto();
        dto.Type = FieldDefinitionDto.TypeObject;

        // Act
        dto.Fields = [CreateNestedField(ValidationConstants.MaxNestingDepth + 1)];
        var result = _validator.Validate(dto);

        // Assert
        result.IsValid.ShouldBeFalse();
    }

    private static FieldDefinitionDto CreateNestedField(int depth)
    {
        if (depth <= 1)
        {
            var leaf = CreateValidFieldDto("leaf");
            leaf.Type = FieldDefinitionDto.TypeString;
            return leaf;
        }

        var field = CreateValidFieldDto($"level{depth}");
        field.Type = FieldDefinitionDto.TypeObject;
        field.Fields = [CreateNestedField(depth - 1)];
        return field;
    }
}