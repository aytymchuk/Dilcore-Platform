using Shouldly;

namespace Dilcore.Data.Actors.Abstractions.Tests;

[TestFixture]
public class CreateRecordGrainResultTests
{
    [Test]
    public void Success_ValidArguments_PopulatesCreatedRecordFields()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var timestamp = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);

        // Act
        var result = CreateRecordGrainResult.Success(id, 1L, timestamp, timestamp, "{\"name\":\"Acme\"}");

        // Assert
        result.Succeeded.ShouldBeTrue();
        result.ErrorCode.ShouldBeNull();
        result.Id.ShouldBe(id);
        result.ETag.ShouldBe(1L);
        result.CreatedAt.ShouldBe(timestamp);
        result.UpdatedAt.ShouldBe(timestamp);
        result.DataJson.ShouldBe("{\"name\":\"Acme\"}");
    }

    [Test]
    public void AlreadyExists_ReturnsFailureWithAlreadyExistsCode()
    {
        // Act
        var result = CreateRecordGrainResult.AlreadyExists();

        // Assert
        result.Succeeded.ShouldBeFalse();
        result.ErrorCode.ShouldBe(CreateRecordGrainResult.AlreadyExistsCode);
    }
}