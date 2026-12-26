using Dilcore.Tenancy.Contracts.Tenants.Create;
using FluentValidation.TestHelper;

namespace Dilcore.Tenancy.Contracts.Tests.Tenants.Create;

[TestFixture]
public class CreateTenantDtoValidatorTests
{
    private CreateTenantDtoValidator _validator;

    [SetUp]
    public void Setup()
    {
        _validator = new CreateTenantDtoValidator();
    }

    [Test]
    public void Should_Have_Error_When_Name_Is_Empty()
    {
        // Arrange
        var model = new CreateTenantDto { Name = string.Empty };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name is required");
    }

    [Test]
    public void Should_Have_Error_When_Name_Is_Less_Than_2_Characters()
    {
        // Arrange
        var model = new CreateTenantDto { Name = "a" };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name must be at least 2 characters");
    }

    [Test]
    public void Should_Have_Error_When_Name_Exceeds_100_Characters()
    {
        // Arrange
        var model = new CreateTenantDto { Name = new string('a', 101) };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name must not exceed 100 characters");
    }

    [Test]
    public void Should_Not_Have_Error_When_Name_Is_Valid()
    {
        // Arrange
        var model = new CreateTenantDto { Name = "Valid Name" };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Name);
    }

    [Test]
    public void Should_Have_Error_When_Description_Exceeds_500_Characters()
    {
        // Arrange
        var model = new CreateTenantDto
        {
            Name = "Valid Name",
            Description = new string('a', 501)
        };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Description)
              .WithErrorMessage("Description must not exceed 500 characters");
    }

    [Test]
    public void Should_Not_Have_Error_When_Description_Is_Null_Or_Empty()
    {
        // Arrange
        var model1 = new CreateTenantDto { Name = "Valid Name", Description = null };

        // Act
        var result1 = _validator.TestValidate(model1);

        // Assert
        result1.ShouldNotHaveValidationErrorFor(x => x.Description);

        // Arrange
        var model2 = new CreateTenantDto { Name = "Valid Name", Description = string.Empty };

        // Act
        var result2 = _validator.TestValidate(model2);

        // Assert
        result2.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    [Test]
    public void Should_Not_Have_Error_When_Description_Is_Valid()
    {
        // Arrange
        var model = new CreateTenantDto { Name = "Valid Name", Description = "Valid Description" };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    [Test]
    public void Should_Have_Error_When_Name_Does_Not_Contain_Alphanumeric_Characters()
    {
        // Arrange
        var model = new CreateTenantDto { Name = "!!!" };

        // Act
        var result = _validator.TestValidate(model);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name)
              .WithErrorMessage("Name must contain at least one alphanumeric character");
    }
}