using Dilcore.Domain.Abstractions;

namespace Dilcore.Blueprints.Domain.Tests.Entities;

[TestFixture]
public class EntityDefinitionTests
{
    [Test]
    public void Should_SetAllProperties_WhenInstantiated()
    {
        // Act
        var id = Guid.CreateVersion7();
        var extendsId = Guid.CreateVersion7();
        var metadata = new EntityMetadata { Tags = ["crm", "sales"] };
        var entity = new EntityDefinition
        {
            Id = id,
            DisplayName = "Invoice Record",
            Description = "Tracks all invoices",
            IsAbstract = false,
            ExtendsEntityId = extendsId,
            Metadata = metadata
        };

        // Assert
        AssertInstantiatedEntity(entity, id, extendsId, metadata);
    }

    private static void AssertInstantiatedEntity(
        EntityDefinition entity,
        Guid id,
        Guid extendsId,
        EntityMetadata metadata)
    {
        entity.Id.ShouldBe(id);
        entity.SchemaName.ShouldBe("invoiceRecord");
        entity.DisplayName.ShouldBe("Invoice Record");
        entity.Description.ShouldBe("Tracks all invoices");
        entity.IsAbstract.ShouldBe(false);
        entity.ExtendsEntityId.ShouldBe(extendsId);
        entity.Metadata.ShouldBe(metadata);
    }

    [Test]
    public void Should_BeAssignableToBaseDomain()
    {
        // Act
        var entity = new EntityDefinition
        {
            DisplayName = "Test"
        };

        // Assert
        entity.ShouldBeAssignableTo<BaseDomain>();
    }

    [Test]
    public void Fields_ShouldDefaultToEmptyList()
    {
        // Act
        var entity = new EntityDefinition
        {
            DisplayName = "Test"
        };

        // Assert
        entity.Fields.ShouldNotBeNull();
        entity.Fields.ShouldBeEmpty();
    }

    [Test]
    public void Metadata_ShouldDefaultToEmptyInstance()
    {
        // Act
        var entity = new EntityDefinition
        {
            DisplayName = "Test"
        };

        // Assert
        entity.Metadata.ShouldNotBeNull();
        entity.Metadata.Tags.ShouldBeEmpty();
    }

    [Test]
    public void Description_ShouldDefaultToNull()
    {
        // Act
        var entity = new EntityDefinition
        {
            DisplayName = "Test"
        };

        // Assert
        entity.Description.ShouldBeNull();
    }

    [Test]
    public void ExtendsEntityId_ShouldDefaultToNull()
    {
        // Act
        var entity = new EntityDefinition
        {
            DisplayName = "Test"
        };

        // Assert
        entity.ExtendsEntityId.ShouldBeNull();
    }

    [Test]
    public void IsAbstract_ShouldDefaultToFalse()
    {
        // Act
        var entity = new EntityDefinition
        {
            DisplayName = "Test"
        };

        // Assert
        entity.IsAbstract.ShouldBe(false);
    }

    [Test]
    public void AddField_ShouldAppendField()
    {
        // Arrange
        var entity = new EntityDefinition { DisplayName = "Test" };
        var field = CreateField("amount", "Amount", FieldType.Number);

        // Act
        entity.AddField(field);

        // Assert
        entity.Fields.Count.ShouldBe(1);
        entity.Fields[0].ShouldBe(field);
    }

    [Test]
    public void AddField_ShouldPreserveExistingFields()
    {
        // Act
        var field1 = CreateField("name", "Name", FieldType.String);
        var entity = new EntityDefinition([field1]) { DisplayName = "Test" };
        var field2 = CreateField("active", "Active", FieldType.Boolean);
        entity.AddField(field2);

        // Assert
        entity.Fields.Count.ShouldBe(2);
        entity.Fields[0].ShouldBe(field1);
        entity.Fields[1].ShouldBe(field2);
    }

    [Test]
    public void RemoveField_ShouldRemoveMatchingField()
    {
        // Arrange
        var field = new FieldDefinition
        {
            SchemaName = "amount",
            DisplayName = "Amount",
            Type = FieldType.Number
        };
        var entity = new EntityDefinition([field])
        {
            DisplayName = "Test"
        };

        // Act
        entity.RemoveField("amount");

        // Assert
        entity.Fields.ShouldBeEmpty();
    }

    [Test]
    public void RemoveField_ShouldNotAffectOtherFields()
    {
        // Act
        var keepField = CreateField("name", "Name", FieldType.String);
        var removeField = CreateField("temp", "Temp", FieldType.String);
        var entity = new EntityDefinition([keepField, removeField]) { DisplayName = "Test" };
        entity.RemoveField("temp");

        // Assert
        entity.Fields.Count.ShouldBe(1);
        entity.Fields[0].ShouldBe(keepField);
    }

    private static FieldDefinition CreateField(string schemaName, string displayName, FieldType type)
    {
        return new FieldDefinition
        {
            SchemaName = schemaName,
            DisplayName = displayName,
            Type = type
        };
    }

    [Test]
    public void RemoveField_WithNonExistentSchemaName_ShouldNotChangeFields()
    {
        // Arrange
        var field = new FieldDefinition
        {
            SchemaName = "name",
            DisplayName = "Name",
            Type = FieldType.String
        };
        var entity = new EntityDefinition([field])
        {
            DisplayName = "Test"
        };

        // Act
        entity.RemoveField("nonexistent");

        // Assert
        entity.Fields.Count.ShouldBe(1);
    }

    [Test]
    public void Constructor_WithFields_ShouldInitializeFields()
    {
        // Act
        var entity = new EntityDefinition([CreateField("name", "Name", FieldType.String)])
        {
            DisplayName = "Test"
        };

        // Assert
        entity.Fields.Count.ShouldBe(1);
        entity.Fields[0].SchemaName.ShouldBe("name");
    }

    [Test]
    public void Constructor_WithNull_ShouldInitializeEmptyFields()
    {
        // Act
        var entity = new EntityDefinition(fields: null)
        {
            DisplayName = "Test"
        };

        // Assert
        entity.Fields.ShouldNotBeNull();
        entity.Fields.ShouldBeEmpty();
    }

    [Test]
    public void SchemaName_ShouldBeGeneratedFromDisplayName()
    {
        // Act
        var entity = new EntityDefinition { DisplayName = "Invoice Record" };

        // Assert
        entity.SchemaName.ShouldBe("invoiceRecord");
    }

    [TestCase("My Entity", "myEntity")]
    [TestCase("  Leading Spaces  ", "leadingSpaces")]
    [TestCase("Special!@#Chars$%^", "specialChars")]
    [TestCase("Multiple   Spaces", "multipleSpaces")]
    [TestCase("Already-Hyphenated", "alreadyHyphenated")]
    [TestCase("Mixed CASE Name", "mixedCaseName")]
    [TestCase("dots.and_underscores", "dotsAndUnderscores")]
    public void SchemaName_ShouldNormalizeDisplayName(string displayName, string expected)
    {
        // Act
        var entity = new EntityDefinition { DisplayName = displayName };

        // Assert
        entity.SchemaName.ShouldBe(expected);
    }

    [Test]
    public void SchemaName_CanBeExplicitlySet()
    {
        // Act
        var entity = new EntityDefinition
        {
            SchemaName = "custom-name",
            DisplayName = "Invoice Record"
        };

        // Assert
        entity.SchemaName.ShouldBe("custom-name");
    }
}