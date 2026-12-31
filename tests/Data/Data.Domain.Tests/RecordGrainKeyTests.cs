using Shouldly;

namespace Dilcore.Data.Domain.Tests;

[TestFixture]
public class RecordGrainKeyTests
{
    [Test]
    public void Format_ValidComponents_ReturnsPipeSeparatedKey()
    {
        // Arrange
        var tenantId = Guid.Parse("01950000-0000-7000-8000-000000000001");
        var recordId = Guid.Parse("01950000-0000-7000-8000-000000000002");

        // Act
        var key = RecordGrainKey.Format(tenantId, "customer", recordId);

        // Assert
        key.ShouldBe($"{tenantId:D}|customer|{recordId:D}");
    }

    [Test]
    public void Format_EmptyTenantId_ThrowsArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(FormatEmptyTenant);

        void FormatEmptyTenant() => RecordGrainKey.Format(Guid.Empty, "customer", Guid.CreateVersion7());
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("customer|order")]
    public void Format_InvalidSchemaName_ThrowsArgumentException(string schemaName)
    {
        // Act & Assert
        Should.Throw<ArgumentException>(FormatInvalidSchema);

        void FormatInvalidSchema() => RecordGrainKey.Format(Guid.CreateVersion7(), schemaName, Guid.CreateVersion7());
    }

    [Test]
    public void Format_EmptyRecordId_ThrowsArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(FormatEmptyRecord);

        void FormatEmptyRecord() => RecordGrainKey.Format(Guid.CreateVersion7(), "customer", Guid.Empty);
    }

    [Test]
    public void Parse_ValidKey_ReturnsDecodedComponents()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();
        var recordId = Guid.CreateVersion7();
        var key = RecordGrainKey.Format(tenantId, "customerOrder", recordId);

        // Act
        var parsed = RecordGrainKey.Parse(key);

        // Assert
        parsed.TenantId.ShouldBe(tenantId);
        parsed.EntitySchemaName.ShouldBe("customerOrder");
        parsed.RecordId.ShouldBe(recordId);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("invalid")]
    [TestCase("00000000-0000-0000-0000-000000000000|customer|01950000-0000-7000-8000-000000000002")]
    [TestCase("01950000-0000-7000-8000-000000000001||01950000-0000-7000-8000-000000000002")]
    [TestCase("01950000-0000-7000-8000-000000000001|customer|00000000-0000-0000-0000-000000000000")]
    [TestCase("01950000-0000-7000-8000-000000000001|customer|01950000-0000-7000-8000-000000000002|extra")]
    public void Parse_InvalidKey_ThrowsInvalidOperationException(string? rawKey)
    {
        // Act & Assert
        Should.Throw<InvalidOperationException>(ParseInvalid);

        void ParseInvalid() => RecordGrainKey.Parse(rawKey);
    }

    [Test]
    public void TryParse_InvalidKey_ReturnsFalse()
    {
        // Act
        var succeeded = RecordGrainKey.TryParse("bad-key", out _);

        // Assert
        succeeded.ShouldBeFalse();
    }
}