using Dilcore.Blueprints.Actors;
using Dilcore.Blueprints.Domain;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

public class FieldSchemaProcessorTests
{
    [Test]
    public void GenerateSchemaNames_WhenFieldsEmpty_ShouldReturnEmptyList()
    {
        var result = FieldSchemaProcessor.GenerateSchemaNames([]);

        result.ShouldBeEmpty();
    }

    [Test]
    public void GenerateSchemaNames_WhenDisplayNameProvided_ShouldGenerateCamelCaseSchemaName()
    {
        var fields = new[] { Field("", "First Name") };

        var result = FieldSchemaProcessor.GenerateSchemaNames(fields);

        AssertSingleSchemaName(result, "firstName");
    }

    [Test]
    public void GenerateSchemaNames_WhenExplicitSchemaNameNeedsNormalization_ShouldNormalize()
    {
        var fields = new[] { Field("Custom_Name", "Display Name") };

        var result = FieldSchemaProcessor.GenerateSchemaNames(fields);

        AssertSingleSchemaName(result, "customName");
    }

    [Test]
    public void GenerateSchemaNames_WhenNestedFields_ShouldRecurse()
    {
        var fields = new[] { Field("", "Address", "Object", [Field("", "Street Name")]) };

        var result = FieldSchemaProcessor.GenerateSchemaNames(fields);

        AssertNestedAddressSchemaNames(result);
    }

    [Test]
    public void MergeWithExisting_WhenIncomingMatchesExisting_ShouldPreserveSchemaName()
    {
        var existing = new[] { Field("existingField", "Existing") };
        var incoming = new[] { Field("existingField", "Updated Display") };

        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        AssertSingleSchemaName(result, "existingField");
    }

    [Test]
    public void MergeWithExisting_WhenIncomingNew_ShouldGenerateSchemaName()
    {
        var existing = new[] { Field("oldField", "Old") };
        var incoming = new[] { Field("", "New Field") };

        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        AssertSingleSchemaName(result, "newField");
    }

    [Test]
    public void MergeWithExisting_WhenCaseInsensitiveMatch_ShouldPreserveExistingSchemaName()
    {
        var existing = new[] { Field("myField", "My Field") };
        var incoming = new[] { Field("MYFIELD", "My Field") };

        var result = FieldSchemaProcessor.MergeWithExisting(incoming, existing);

        AssertSingleSchemaName(result, "myField");
    }

    [Test]
    public void FindDuplicate_WhenNoDuplicates_ShouldReturnNull()
    {
        var fields = new[] { Field("a", "A"), Field("b", "B") };

        var result = FieldSchemaProcessor.FindDuplicate(fields);

        result.ShouldBeNull();
    }

    [Test]
    public void FindDuplicate_WhenDuplicateAtSameLevel_ShouldReturnDuplicateName()
    {
        var fields = new[] { Field("a", "A"), Field("a", "A2") };

        var result = FieldSchemaProcessor.FindDuplicate(fields);

        result.ShouldBe("a");
    }

    [Test]
    public void FindDuplicate_WhenCaseInsensitiveDuplicate_ShouldReturnDuplicateName()
    {
        var fields = new[] { Field("myField", "A"), Field("myfield", "B") };

        var result = FieldSchemaProcessor.FindDuplicate(fields);

        result.ShouldNotBeNull();
        result.Equals("myfield", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
    }

    [Test]
    public void FindDuplicate_WhenDuplicateInNestedFields_ShouldReturnDuplicateName()
    {
        var fields = new[] { Field("parent", "Parent", "Object", [Field("a", "A"), Field("a", "A2")]) };

        var result = FieldSchemaProcessor.FindDuplicate(fields);

        result.ShouldBe("a");
    }

    public static IEnumerable<string> ReservedSchemaNames =>
        EntityDefinitionLimits.ReservedSchemaNames;

    [TestCaseSource(nameof(ReservedSchemaNames))]
    public void ValidateSchemaNames_ReservedNames_ShouldReturnError(string reserved)
    {
        var fields = new[] { Field(reserved, reserved) };

        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        result.ShouldContain("reserved");
    }

    [Test]
    public void ValidateSchemaNames_WhenCollisionWithEntitySchemaName_ShouldReturnError()
    {
        var fields = new[] { Field("myEntity", "My Entity") };

        var result = FieldSchemaProcessor.ValidateSchemaNames(fields, "myEntity");

        result.ShouldContain("collides with entity schema name");
    }

    [Test]
    public void ValidateSchemaNames_WhenDuplicateSchemaNamesDifferByCase_ShouldReturnError()
    {
        var fields = new[] { Field("dup", "Duplicate"), Field("DUP", "Duplicate Again") };

        var result = FieldSchemaProcessor.ValidateSchemaNames(fields);

        result.ShouldContain("Duplicate field schema name");
    }

    [Test]
    public void ValidateSchemaNames_WhenValid_ShouldReturnNull()
    {
        var fields = new[] { Field("validField", "Valid") };

        var result = FieldSchemaProcessor.ValidateSchemaNames(fields, "myEntity");

        result.ShouldBeNull();
    }

    [Test]
    public void ComputeChanges_WhenFieldAdded_ShouldIncludeInAdded()
    {
        var oldFields = new[] { Field("a", "A") };
        var newFields = new[] { Field("a", "A"), Field("b", "B") };

        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        result.Added.ShouldContain("b");
        result.Removed.ShouldBeEmpty();
    }

    [Test]
    public void ComputeChanges_WhenFieldRemoved_ShouldIncludeInRemoved()
    {
        var oldFields = new[] { Field("a", "A"), Field("b", "B") };
        var newFields = new[] { Field("a", "A") };

        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        result.Added.ShouldBeEmpty();
        result.Removed.ShouldContain("b");
    }

    [Test]
    public void ComputeChanges_WhenNestedFields_ShouldCollectAllSchemaNames()
    {
        var oldFields = new[] { Field("parent", "Parent", "Object", [Field("child", "Child")]) };
        var newFields = new[] { Field("parent", "Parent", "Object", []) };

        var result = FieldSchemaProcessor.ComputeChanges(oldFields, newFields);

        result.Removed.ShouldContain("child");
    }

    [Test]
    public void MergeValidateAndComputeChanges_WithNestedFields_ShouldTrackNestedSchemaNameChanges()
    {
        var existing = CreateAddressFields("street", "zipCode");
        var incoming = CreateIncomingAddressFields();

        var merged = FieldSchemaProcessor.MergeWithExisting(incoming, existing);
        FieldSchemaProcessor.ValidateSchemaNames(merged, "customer").ShouldBeNull();
        AssertNestedAddressChanges(FieldSchemaProcessor.ComputeChanges(existing, merged));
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
