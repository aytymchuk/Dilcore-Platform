using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Shouldly;

namespace Dilcore.Blueprints.Contracts.Tests.EntityDefinitions;

[TestFixture]
public class RelationshipTextValidatorTests
{
    private const int TooLong = 201;

    [Test]
    public void Field_WithLongDescription_ShouldFail()
    {
        // Arrange
        var dto = new FieldDefinitionDto
        {
            DisplayName = "Note",
            Type = "String",
            Description = new string('a', TooLong)
        };

        // Act
        var result = new FieldDefinitionDtoValidator().TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Test]
    public void Create_WithoutTexts_ShouldPass()
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = Guid.CreateVersion7()
        };

        // Act
        var result = new CreateEntityReferenceDtoValidator().TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void Create_WithInvalidTexts_ShouldFailForEach()
    {
        // Arrange
        var dto = CreateInvalidTexts();

        // Act
        var result = new CreateEntityReferenceDtoValidator().TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name);
        result.ShouldHaveValidationErrorFor(x => x.ReverseName);
        result.ShouldHaveValidationErrorFor(x => x.Description);
        result.ShouldHaveValidationErrorFor(x => x.ReverseDescription);
        result.ShouldHaveValidationErrorFor(x => x.ReverseSchemaName);
    }

    [TestCase("!!!", false)]
    [TestCase("Order Items", true)]
    [TestCase("", true)]
    public void Create_ReverseSchemaName_ShouldNeedALetterOrDigit(string name, bool isValid)
    {
        // Arrange
        var dto = new CreateEntityReferenceDto
        {
            ReferenceType = "OneToOne",
            RelatedEntityDefinitionId = Guid.CreateVersion7(),
            ReverseSchemaName = name
        };

        // Act
        var result = new CreateEntityReferenceDtoValidator().TestValidate(dto);

        // Assert
        result.IsValid.ShouldBe(isValid);
    }

    [TestCase("Замовлення")]
    [TestCase("订单")]
    [TestCase("Łódź")]
    [TestCase("٤٢")]
    public void Update_WithNamesInAnyLanguage_ShouldPass(string name)
    {
        // Arrange
        var dto = new UpdateEntityReferenceDto { Name = name, ReverseName = name };

        // Act
        var result = new UpdateEntityReferenceDtoValidator().TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [TestCase("")]
    [TestCase("a")]
    [TestCase("!!!")]
    [TestCase("😀📦")]
    public void Update_WithInvalidNames_ShouldFail(string name)
    {
        // Arrange
        var dto = new UpdateEntityReferenceDto { Name = name, ReverseName = name };

        // Act
        var result = new UpdateEntityReferenceDtoValidator().TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name);
        result.ShouldHaveValidationErrorFor(x => x.ReverseName);
    }

    [Test]
    public void Update_WithNamesAndNoDescriptions_ShouldPass()
    {
        // Arrange
        var dto = new UpdateEntityReferenceDto { Name = "Buyer", ReverseName = "Orders" };

        // Act
        var result = new UpdateEntityReferenceDtoValidator().TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    private static CreateEntityReferenceDto CreateInvalidTexts() => new()
    {
        ReferenceType = "OneToOne",
        RelatedEntityDefinitionId = Guid.CreateVersion7(),
        Name = "a",
        ReverseName = "!!!",
        Description = new string('a', TooLong),
        ReverseDescription = new string('a', TooLong),
        ReverseSchemaName = new string('a', 65)
    };
}