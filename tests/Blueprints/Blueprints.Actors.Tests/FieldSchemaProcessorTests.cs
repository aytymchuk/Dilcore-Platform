using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

public class FieldSchemaProcessorTests
{
    [Test]
    public void GenerateSchemaNames_WhenFieldsEmpty_ShouldReturnEmptyList()
    {
        // Act
        var result = FieldSchemaProcessor.GenerateSchemaNames([]);

        // Assert
        result.ShouldBeEmpty();
    }

    [Test]
    public void GenerateSchemaNames_WhenDisplayNameProvided_ShouldGenerateCamelCaseSchemaName()
    {
        // Act
        var fields = new[] { Field("", "First Name") };
        var result = FieldSchemaProcessor.GenerateSchemaNames(fields);

        // Assert
        AssertSingleSchemaName(result, "firstName");
    }

    [Test]
    public void GenerateSchemaNames_WhenExplicitSchemaNameNeedsNormalization_ShouldNormalize()
    {
        // Act
        var fields = new[] { Field("Custom_Name", "Display Name") };
        var result = FieldSchemaProcessor.GenerateSchemaNames(fields);

        // Assert
        AssertSingleSchemaName(result, "customName");
    }

    [Test]
    public void GenerateSchemaNames_WhenNestedFields_ShouldRecurse()
    {
        // Act
        var fields = new[] { Field("", "Address", "Object", [Field("", "Street Name")]) };
        var result = FieldSchemaProcessor.GenerateSchemaNames(fields);

        // Assert
        AssertNestedAddressSchemaNames(result);
    }

    [Test]
    public void MergeWithExisting_WhenIncomingMatchesExisting_ShouldPreserveSchemaName()
    {
        // Act
        var existing = new[] { Field("existingField", "Existing") };
        var incoming = new[] { Field("existingField", "Updated Display") };
        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        // Assert
        AssertSingleSchemaName(result, "existingField");
    }

    [Test]
    public void MergeWithExisting_WhenIncomingNew_ShouldGenerateSchemaName()
    {
        // Act
        var existing = new[] { Field("oldField", "Old") };
        var incoming = new[] { Field("", "New Field") };
        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        // Assert
        AssertSingleSchemaName(result, "newField");
    }

    [Test]
    public void MergeWithExisting_WhenCaseInsensitiveMatch_ShouldPreserveExistingSchemaName()
    {
        // Act
        var existing = new[] { Field("myField", "My Field") };
        var incoming = new[] { Field("MYFIELD", "My Field") };
        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        // Assert
        AssertSingleSchemaName(result, "myField");
    }

    [Test]
    public void FindDuplicate_WhenNoDuplicates_ShouldReturnNull()
    {
        // Act
        var fields = new[] { Field("a", "A"), Field("b", "B") };
        var result = FieldSchemaProcessor.FindDuplicate(fields);

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void FindDuplicate_WhenDuplicateAtSameLevel_ShouldReturnDuplicateName()
    {
        // Act
        var fields = new[] { Field("a", "A"), Field("a", "A2") };
        var result = FieldSchemaProcessor.FindDuplicate(fields);

        // Assert
        result!.Field.SchemaName.ShouldBe("a");
    }

    [Test]
    public void FindDuplicate_WhenCaseInsensitiveDuplicate_ShouldReturnDuplicateName()
    {
        // Act
        var fields = new[] { Field("myField", "A"), Field("myfield", "B") };
        var result = FieldSchemaProcessor.FindDuplicate(fields);

        // Assert
        result.ShouldNotBeNull();
        result.Field.SchemaName.Equals("myfield", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
    }

    [Test]
    public void FindDuplicate_WhenDuplicateInNestedFields_ShouldReturnDuplicateName()
    {
        // Act
        var fields = new[] { Field("parent", "Parent", "Object", [Field("a", "A"), Field("a", "A2")]) };
        var result = FieldSchemaProcessor.FindDuplicate(fields);

        // Assert
        result!.Field.SchemaName.ShouldBe("a");
    }

    public static IEnumerable<string> ReservedSchemaNames =>
        EntityDefinitionLimits.ReservedSchemaNames;

    [TestCaseSource(nameof(ReservedSchemaNames))]
    public void ValidateSchemaNames_ReservedNames_ShouldReturnError(string reserved)
    {
        // Arrange
        var fields = new[] { Field(reserved, reserved) };

        // Act
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result!.Message.ShouldContain("reserved");
    }

    [TestCaseSource(nameof(ReservedSchemaNames))]
    public void ValidateSchemaNames_NestedReservedNames_ShouldReturnErrorWithPath(string reserved)
    {
        // Arrange
        var fields = new[]
        {
            Field("details", "Details", "Object", [Field(reserved, reserved)])
        };

        // Act
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result.ShouldNotBeNull();
        result.Path.ShouldBe("fields[0].fields[0]");
        result.Message.ShouldContain("reserved");
    }

    [Test]
    public void ValidateSchemaNames_WhenSameNameOnDifferentLevels_ShouldReturnNull()
    {
        // Arrange
        var fields = new[] { Field("city", "City"), Field("address", "Address", "Object", [Field("city", "City")]) };

        // Act
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void ValidateSchemaNames_WhenDuplicateSchemaNamesDifferByCase_ShouldReturnError()
    {
        // Act
        var fields = new[] { Field("dup", "Duplicate"), Field("DUP", "Duplicate Again") };
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result!.Message.ShouldContain("Duplicate field schema name");
    }

    [Test]
    public void ValidateSchemaNames_WhenValid_ShouldReturnNull()
    {
        // Act
        var fields = new[] { Field("validField", "Valid") };
        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public void ComputeChanges_WhenFieldAdded_ShouldIncludeInAdded()
    {
        // Act
        var oldFields = new[] { Field("a", "A") };
        var newFields = new[] { Field("a", "A"), Field("b", "B") };
        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        // Assert
        result.Added.ShouldContain("b");
        result.Removed.ShouldBeEmpty();
    }

    [Test]
    public void ComputeChanges_WhenFieldRemoved_ShouldIncludeInRemoved()
    {
        // Act
        var oldFields = new[] { Field("a", "A"), Field("b", "B") };
        var newFields = new[] { Field("a", "A") };
        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        // Assert
        result.Added.ShouldBeEmpty();
        result.Removed.ShouldContain("b");
    }

    [Test]
    public void ComputeChanges_WhenNestedFields_ShouldCollectAllSchemaNames()
    {
        // Act
        var oldFields = new[] { Field("parent", "Parent", "Object", [Field("child", "Child")]) };
        var newFields = new[] { Field("parent", "Parent", "Object", []) };
        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        // Assert
        result.Removed.ShouldContain("child");
    }

    [Test]
    public void MergeValidateAndComputeChanges_WithNestedFields_ShouldTrackNestedSchemaNameChanges()
    {
        // Act
        var existing = CreateAddressFields("street", "zipCode");
        var incoming = CreateIncomingAddressFields();
        var merged = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        // Assert
        FieldSchemaProcessor.ValidateSchemaNames(merged).ShouldBeNull();
        AssertNestedAddressChanges(FieldSchemaProcessor.ComputeChanges(existing, merged));
    }

    [Test]
    public void MergeWithExisting_WhenNumberedNameDiffersInCase_ShouldKeepTheSavedOne()
    {
        // Arrange
        var existing = new[] { Field("totalprice2", "TOTAL Price") };
        var incoming = new[] { Field("", "Total price") };

        // Act
        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing, ["totalPrice"]);

        // Assert
        AssertSingleSchemaName(result, "totalprice2");
    }

    [Test]
    public void ComputeChanges_WhenTheSameNameStaysOnAnotherLevel_ShouldReportTheRemovedField()
    {
        // Arrange
        var street = Field("street", "Street");
        var city = Field("city", "City");
        var oldFields = new[] { city, Field("address", "Address", "Object", [city, street]) };
        var newFields = new[] { city, Field("address", "Address", "Object", [street]) };

        // Act
        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        // Assert
        result.Removed.ShouldBe(["city"]);
    }

    private static FieldDefinitionGrainDto Field(
        string schemaName,
        string displayName,
        string type = "String",
        FieldDefinitionGrainDto[]? fields = null) =>
        FieldDefinitionGrainDtoFactory.Create(schemaName, displayName, type, fields);

    private static FieldDefinitionGrainDto[] CreateAddressFields(string firstChild, string secondChild) =>
    [
        Field("address", "Address", "Object", [Field(firstChild, firstChild), Field(secondChild, secondChild)])
    ];

    private static FieldDefinitionGrainDto[] CreateIncomingAddressFields() =>
    [
        Field("", "Address", "Object", [Field("street", "Street"), Field("", "City")])
    ];

    private static void AssertSingleSchemaName(IReadOnlyList<FieldDefinitionGrainDto> result, string schemaName)
    {
        result.Count.ShouldBe(1);
        result[0].SchemaName.ShouldBe(schemaName);
    }

    private static void AssertNestedAddressSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> result)
    {
        result.Count.ShouldBe(1);
        result[0].SchemaName.ShouldBe("address");
        result[0].Fields!.Length.ShouldBe(1);
        result[0].Fields![0].SchemaName.ShouldBe("streetName");
    }

    private static void AssertNestedAddressChanges(FieldChanges changes)
    {
        changes.Added.ShouldContain("city");
        changes.Removed.ShouldContain("zipCode");
    }
}