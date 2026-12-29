using Dilcore.Tenancy.Contracts.Tenants.Update;
using FluentValidation.TestHelper;

namespace Dilcore.Tenancy.Contracts.Tests.Tenants.Update;

[TestFixture]
public class UpdateTenantDtoValidatorTests
{
    private readonly UpdateTenantDtoValidator _validator = new();

    [TestCase("", "Name is required")]
    [TestCase("a", "Name must be at least 2 characters")]
    [TestCase("!!!", "Name must contain at least one alphanumeric character")]
    public void Validate_InvalidName_HasError(string name, string message)
    {
        // Act
        var result = _validator.TestValidate(Request(name));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name).WithErrorMessage(message);
    }

    [Test]
    public void Validate_TooLongTexts_HasErrors()
    {
        // Arrange
        var request = Request(new string('a', 101));
        request.Description = new string('a', 501);

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name)
            .WithErrorMessage("Name must not exceed 100 characters");
        result.ShouldHaveValidationErrorFor(x => x.Description)
            .WithErrorMessage("Description must not exceed 500 characters");
    }

    [Test]
    public void Validate_WithoutETag_HasError()
    {
        // Arrange
        var request = Request("Valid name");
        request.ETag = 0;

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ETag).WithErrorMessage("ETag is required");
    }

    [Test]
    public void Validate_ValidRequest_HasNoErrors()
    {
        // Act
        var result = _validator.TestValidate(Request("Valid name"));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    private static UpdateTenantDto Request(string name) => new() { Name = name, ETag = -5 };
}