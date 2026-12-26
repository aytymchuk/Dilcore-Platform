namespace Dilcore.Blueprints.Domain.Tests.Entities;

public class FieldDefinitionTests
{
    [Test]
    public void Should_SetAllProperties_WhenInstantiated()
    {
        // Act
        var field = new FieldDefinition
        {
            SchemaName = "total_amount",
            DisplayName = "Total Amount",
            Type = FieldType.Number
        };

        // Assert
        field.SchemaName.ShouldBe("total_amount");
        field.DisplayName.ShouldBe("Total Amount");
        field.Type.ShouldBe(FieldType.Number);
    }

    [TestCase(FieldType.String)]
    [TestCase(FieldType.Number)]
    [TestCase(FieldType.Boolean)]
    [TestCase(FieldType.DateTime)]
    [TestCase(FieldType.File)]
    [TestCase(FieldType.Identifier)]
    public void Should_SupportPrimitiveFieldTypes(FieldType type)
    {
        // Act
        var field = new FieldDefinition
        {
            SchemaName = "test_field",
            DisplayName = "Test",
            Type = type
        };

        // Assert
        field.Type.ShouldBe(type);
    }

    [Test]
    public void ComplexField_ShouldBeAssignableToFieldDefinition()
    {
        // Act
        var complex = new ComplexFieldDefinition
        {
            SchemaName = "address",
            DisplayName = "Address",
            Type = FieldType.Object
        };

        // Assert
        complex.ShouldBeAssignableTo<FieldDefinition>();
    }

    [TestCase(FieldType.String)]
    [TestCase(FieldType.Number)]
    [TestCase(FieldType.Boolean)]
    [TestCase(FieldType.DateTime)]
    [TestCase(FieldType.File)]
    [TestCase(FieldType.Identifier)]
    public void ComplexField_ShouldRejectNonComplexTypes(FieldType type)
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => new ComplexFieldDefinition
        {
            SchemaName = "test",
            DisplayName = "Test",
            Type = type
        });
    }

    [TestCase(FieldType.Object)]
    [TestCase(FieldType.Array)]
    public void ComplexField_ShouldAcceptComplexTypes(FieldType type)
    {
        // Act & Assert
        Should.NotThrow(() => new ComplexFieldDefinition
        {
            SchemaName = "test",
            DisplayName = "Test",
            Type = type
        });
    }

    [Test]
    public void ComplexField_Fields_ShouldDefaultToEmpty()
    {
        // Act
        var complex = new ComplexFieldDefinition
        {
            SchemaName = "address",
            DisplayName = "Address",
            Type = FieldType.Object
        };

        // Assert
        complex.Fields.ShouldNotBeNull();
        complex.Fields.ShouldBeEmpty();
    }

    [Test]
    public void ComplexField_ShouldSupportNestedFields()
    {
        // Act
        var objectField = CreateComplex("address", "Address", FieldType.Object, [CreatePrimitive("street", "Street", FieldType.String)]);

        // Assert
        objectField.Fields.Count.ShouldBe(1);
        objectField.Fields[0].SchemaName.ShouldBe("street");
    }

    [Test]
    public void ComplexField_ShouldSupportDeeplyNestedStructures()
    {
        // Act
        var cityField = CreatePrimitive("city", "City", FieldType.String);
        var locationField = CreateComplex("location", "Location", FieldType.Object, [cityField]);
        var addressField = CreateComplex("address", "Address", FieldType.Object, [locationField]);

        // Assert
        var nested = addressField.Fields[0].ShouldBeOfType<ComplexFieldDefinition>();
        nested.Fields[0].SchemaName.ShouldBe("city");
    }

    [Test]
    public void ArrayField_ShouldSupportNestedItemSchema()
    {
        // Act
        var nameField = CreatePrimitive("product_name", "Product Name", FieldType.String);
        var quantityField = CreatePrimitive("quantity", "Quantity", FieldType.Number);
        var lineItemsField = CreateComplex("line_items", "Line Items", FieldType.Array, [nameField, quantityField]);

        // Assert
        lineItemsField.Fields.Count.ShouldBe(2);
    }

    [Test]
    public void ComplexField_CanBeMixedWithPrimitiveInSameList()
    {
        // Act
        var fields = new List<FieldDefinition>
        {
            CreatePrimitive("title", "Title", FieldType.String),
            CreateComplex("address", "Address", FieldType.Object, [CreatePrimitive("city", "City", FieldType.String)])
        };

        // Assert
        fields.Count.ShouldBe(2);
        fields[0].ShouldBeOfType<FieldDefinition>();
        fields[1].ShouldBeOfType<ComplexFieldDefinition>();
    }

    private static FieldDefinition CreatePrimitive(string schemaName, string displayName, FieldType type)
    {
        return new FieldDefinition
        {
            SchemaName = schemaName,
            DisplayName = displayName,
            Type = type
        };
    }

    private static ComplexFieldDefinition CreateComplex(
        string schemaName,
        string displayName,
        FieldType type,
        List<FieldDefinition> fields)
    {
        return new ComplexFieldDefinition
        {
            SchemaName = schemaName,
            DisplayName = displayName,
            Type = type,
            Fields = fields
        };
    }
}