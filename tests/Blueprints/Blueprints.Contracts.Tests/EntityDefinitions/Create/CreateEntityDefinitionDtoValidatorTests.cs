using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;

namespace Dilcore.Blueprints.Contracts.Tests.EntityDefinitions.Create;

[TestFixture]
public class CreateEntityDefinitionDtoValidatorTests
{
    private CreateEntityDefinitionDtoValidator _validator = null!;

    [SetUp]
    public void Setup()
    {
        _validator = new CreateEntityDefinitionDtoValidator();
    }

    [TestCase("myEntity")]
    [TestCase("validSchemaName")]
    [TestCase("phone-number")]
    [TestCase("my-entity-suffix")]
    public void GivenValidation_WhenSchemaNameFormatIsValid_ThenShouldPass(string schemaName)
    {
        // Arrange
        var dto = new CreateEntityDefinitionDto
        {
            SchemaName = schemaName,
            DisplayName = "My Entity",
            Fields = [],
            Tags = []
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.SchemaName);
    }

    [Test]
    public void GivenValidation_WhenSchemaNameExceedsMaxLength_ThenShouldHaveValidationError()
    {
        // Arrange
        var schemaName = "a" + new string('a', ValidationConstants.SchemaNameMaxLength);
        var dto = new CreateEntityDefinitionDto
        {
            SchemaName = schemaName,
            DisplayName = "My Entity",
            Fields = [],
            Tags = []
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SchemaName)
            .WithErrorMessage($"SchemaName must not exceed {ValidationConstants.SchemaNameMaxLength} characters.");
    }

    [Test]
    public void GivenValidation_WhenSchemaNameIsAtMaxLength_ThenShouldPass()
    {
        // Arrange
        var schemaName = "a" + new string('a', ValidationConstants.SchemaNameMaxLength - 1);
        var dto = new CreateEntityDefinitionDto
        {
            SchemaName = schemaName,
            DisplayName = "My Entity",
            Fields = [],
            Tags = []
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.SchemaName);
    }

    [Test]
    public void GivenValidation_WhenThereAreTooManyReferences_ThenShouldSayRelationships()
    {
        // Arrange
        var reference = new CreateEntityReferenceDto
        {
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            ReferenceType = "ManyToOne"
        };
        var references = Enumerable.Repeat(reference, ValidationConstants.MaxReferencesPerEntity + 1).ToList();
        var dto = new CreateEntityDefinitionDto { DisplayName = "My Entity", References = references };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.References).WithErrorMessage(
            $"An entity must not have more than {ValidationConstants.MaxReferencesPerEntity} relationships.");
    }
}