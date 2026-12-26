namespace Dilcore.Blueprints.Contracts.Tests.EntityDefinitions;

[TestFixture]
public class CreateEntityReferenceDtoValidatorTests
{
    private CreateEntityReferenceDtoValidator _validator = null!;

    [SetUp]
    public void Setup()
    {
        _validator = new CreateEntityReferenceDtoValidator();
    }

    [TestCase("OneToOne")]
    [TestCase("OneToMany")]
    [TestCase("ManyToOne")]
    [TestCase("onetoone")]
    [TestCase("ONETOMANY")]
    public void GivenValidation_WhenReferenceTypeIsValid_ThenShouldPass(string referenceType)
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            ReferenceType = referenceType,
            RelatedEntityDefinitionId = Guid.CreateVersion7()
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.ReferenceType);
    }

    [Test]
    public void GivenValidation_WhenReferenceTypeIsEmpty_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            ReferenceType = "",
            RelatedEntityDefinitionId = Guid.CreateVersion7()
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ReferenceType)
            .WithErrorMessage("ReferenceType is required.");
    }

    [Test]
    public void GivenValidation_WhenReferenceTypeIsInvalid_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            ReferenceType = "ManyToMany",
            RelatedEntityDefinitionId = Guid.CreateVersion7()
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ReferenceType)
            .WithErrorMessage("ReferenceType must be OneToOne, OneToMany, or ManyToOne.");
    }

    [Test]
    public void GivenValidation_WhenRelatedEntityDefinitionIdIsEmpty_ThenShouldHaveValidationError()
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = Guid.Empty
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.RelatedEntityDefinitionId)
            .WithErrorMessage("RelatedEntityDefinitionId is required.");
    }

    [Test]
    public void GivenValidation_WhenAllFieldsValid_ThenShouldPass()
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            SchemaName = "customerOrder",
            ReferenceType = "OneToMany",
            RelatedEntityDefinitionId = Guid.CreateVersion7()
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void GivenValidation_WhenSchemaNameExceedsMaxLength_ThenShouldHaveValidationError()
    {
        // Arrange
        var schemaName = "a" + new string('a', ValidationConstants.SchemaNameMaxLength);
        var dto = new CreateEntityReferenceDto
        {
            SchemaName = schemaName,
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = Guid.CreateVersion7()
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SchemaName)
            .WithErrorMessage($"SchemaName must not exceed {ValidationConstants.SchemaNameMaxLength} characters.");
    }
}