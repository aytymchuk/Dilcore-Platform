namespace Dilcore.Blueprints.Actors.Abstractions.Tests;

[TestFixture]
public class EntitySchemaGrainResultTests
{
    [Test]
    public void Found_ShouldCarryEntityAndMarkFound()
    {
        // Arrange
        var entity = new EntitySchemaGrainDto
        {
            Id = Guid.CreateVersion7(),
            SchemaName = "customer",
            DisplayName = "Customer"
        };

        // Act
        var result = EntitySchemaGrainResult.Found(entity);

        // Assert
        result.Status.ShouldBe(EntitySchemaGrainStatus.Found);
        result.IsFound.ShouldBeTrue();
        result.Entity.ShouldBe(entity);
        result.ErrorMessage.ShouldBeNull();
    }

    [Test]
    public void NotFound_ShouldSetStatusAndErrorMessage()
    {
        // Arrange & Act
        var result = EntitySchemaGrainResult.NotFound("missing");

        // Assert
        result.Status.ShouldBe(EntitySchemaGrainStatus.NotFound);
        result.IsFound.ShouldBeFalse();
        result.Entity.ShouldBeNull();
        result.ErrorMessage.ShouldBe("missing");
    }

    [Test]
    public void Failed_ShouldSetStatusAndErrorMessage()
    {
        // Arrange & Act
        var result = EntitySchemaGrainResult.Failed("broken");

        // Assert
        result.Status.ShouldBe(EntitySchemaGrainStatus.Failed);
        result.IsFound.ShouldBeFalse();
        result.Entity.ShouldBeNull();
        result.ErrorMessage.ShouldBe("broken");
    }
}