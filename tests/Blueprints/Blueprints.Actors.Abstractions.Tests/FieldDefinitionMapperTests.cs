using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Actors.Abstractions.Tests;

[TestFixture]
public class FieldDefinitionMapperTests
{
    [Test]
    public void ToGrainDto_PrimitiveField_ShouldCopyPropertiesWithoutNestedFields()
    {
        // Arrange
        var field = CreateTotalField();

        // Act
        var dto = FieldDefinitionMapper.ToGrainDto(field);

        // Assert
        dto.SchemaName.ShouldBe("total");
        dto.DisplayName.ShouldBe("Total");
        dto.Type.ShouldBe(nameof(FieldType.Number));
        dto.Description.ShouldBe("Order total");
        dto.Fields.ShouldBeNull();
    }

    [Test]
    public void ToGrainDto_ComplexField_ShouldMapNestedFieldsRecursively()
    {
        // Arrange
        var field = CreateAddressWithCity();

        // Act
        var dto = FieldDefinitionMapper.ToGrainDto(field);

        // Assert
        dto.SchemaName.ShouldBe("address");
        dto.Type.ShouldBe(nameof(FieldType.Object));
        var nested = dto.Fields.ShouldNotBeNull().ShouldHaveSingleItem();
        nested.SchemaName.ShouldBe("city");
        nested.Type.ShouldBe(nameof(FieldType.String));
    }

    private static FieldDefinition CreateTotalField() =>
        new()
        {
            SchemaName = "total",
            DisplayName = "Total",
            Type = FieldType.Number,
            Description = "Order total"
        };

    private static ComplexFieldDefinition CreateAddressWithCity() =>
        new()
        {
            SchemaName = "address",
            DisplayName = "Address",
            Type = FieldType.Object,
            Fields =
            [
                new FieldDefinition
                {
                    SchemaName = "city",
                    DisplayName = "City",
                    Type = FieldType.String
                }
            ]
        };
}