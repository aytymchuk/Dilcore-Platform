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

    [Test]
    public void RecordFieldSchema_NestedFields_PreservesHierarchy()
    {
        // Arrange
        var city = new RecordFieldSchema("city", RecordFieldType.String);

        // Act
        var address = new RecordFieldSchema("address", RecordFieldType.Object, [city]);

        // Assert
        address.SchemaName.ShouldBe("address");
        address.Type.ShouldBe(RecordFieldType.Object);
        address.Fields.ShouldHaveSingleItem().ShouldBe(city);
        city.Fields.ShouldBeEmpty();
    }
}