using Shouldly;

namespace Dilcore.Data.Actors.Abstractions.Tests;

[TestFixture]
public class CreateRecordGrainResultTests
{
    [Test]
    public void Success_ValidArguments_PopulatesTheStoredValues()
    {
        // Arrange
        var timestamp = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);

        // Act
        var result = CreateRecordGrainResult.Success(1L, timestamp);

        // Assert
        result.Succeeded.ShouldBeTrue();
        result.ETag.ShouldBe(1L);
        result.CreatedAt.ShouldBe(timestamp);
    }

    [Test]
    public void AlreadyExists_ReturnsFailure()
    {
        // Act
        var result = CreateRecordGrainResult.AlreadyExists();

        // Assert
        result.Succeeded.ShouldBeFalse();
    }
}