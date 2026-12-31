using Shouldly;

namespace Dilcore.Data.Domain.Tests;

[TestFixture]
public class RecordSchemaTypesTests
{
    [Test]
    public void RecordSystemFields_DefinesExpectedFieldNames()
    {
        // Arrange & Act & Assert
        RecordSystemFields.Id.ShouldBe("id");
        RecordSystemFields.ETag.ShouldBe("eTag");
        RecordSystemFields.CreatedAt.ShouldBe("createdAt");
        RecordSystemFields.UpdatedAt.ShouldBe("updatedAt");
    }

}