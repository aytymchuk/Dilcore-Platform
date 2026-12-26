using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions;

public class SchemaNameResolverTests
{
    [Test]
    public void SafeResolve_WhenDisplayNameHasNoAlphanumeric_ShouldReturnValidationError()
    {
        // Act
        var result = SchemaNameGenerator.SafeResolve(null, "!!!");

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
        result.Errors[0].Message.ShouldContain("alphanumeric");
    }

    [Test]
    public void SafeResolve_WhenNameHasNoAlphanumeric_ShouldReturnValidationError()
    {
        // Act
        var result = SchemaNameGenerator.SafeResolve("---", "Fallback");

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
    }

    [Test]
    public void SafeResolve_WhenInputsAreValid_ShouldReturnResolvedSchemaName()
    {
        // Act
        var result = SchemaNameGenerator.SafeResolve(null, "Customer Order");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("customerOrder");
    }
}