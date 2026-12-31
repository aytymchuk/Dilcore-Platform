namespace Dilcore.Data.Core.Tests.Features.Records.Commands.Create;

[TestFixture]
public class RecordValidatorEdgeCaseTests
{
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("[]")]
    [TestCase("\"hello\"")]
    [TestCase("42")]
    [TestCase("null")]
    [TestCase("{broken")]
    [TestCase("""{"title":"a"}{"title":"b"}""")]
    [TestCase("""{"title":"a","title":"b"}""")]
    public void Validate_MalformedOrNonObjectJson_ReturnsDataValidationFailed(string rawJson)
    {
        // Arrange
        var fields = new[] { RecordTestSchemas.Scalar("title", RecordFieldType.String) };

        // Act
        var result = RecordValidator.Validate(rawJson, fields);

        // Assert
        result.IsFailed.ShouldBeTrue();
        var error = result.Errors[0].ShouldBeOfType<ValidationError>();
        error.Code.ShouldBe(ProblemDetailsConstants.DataValidationFailed);
    }

    [Test]
    public void Validate_ExceedsMaxDepth_ReturnsDataValidationFailed()
    {
        // Arrange
        var json = string.Concat(Enumerable.Repeat("{\"a\":", 70)) + "1" + new string('}', 70);

        // Act
        var result = RecordValidator.Validate(json, [RecordTestSchemas.Scalar("title", RecordFieldType.String)]);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ValidationError>().Code.ShouldBe(ProblemDetailsConstants.DataValidationFailed);
    }

    [TestCase("\"42\"")]
    [TestCase("true")]
    [TestCase("NaN")]
    [TestCase("Infinity")]
    [TestCase("-Infinity")]
    [TestCase("99999999999999999999999999999999999999")]
    [TestCase("1e100")]
    public void Validate_InvalidNumber_RejectsCoercionNonFiniteAndOverflow(string rawValue)
    {
        // Arrange
        var json = $$"""{"total":{{rawValue}}}""";

        // Act
        var result = RecordValidator.Validate(json, [RecordTestSchemas.Scalar("total", RecordFieldType.Number)]);

        // Assert
        AssertPathError(result, "total");
    }

    [TestCase("\"2026-03-15\"")]
    [TestCase("\"2026-03-15T12:00:00\"")]
    [TestCase("\"03/15/2026\"")]
    [TestCase("\"2026-02-30T12:00:00Z\"")]
    [TestCase("1700000000")]
    public void Validate_InvalidDateTime_FailsAtFieldPath(string rawValue)
    {
        // Arrange
        var json = $$"""{"orderedAt":{{rawValue}}}""";

        // Act
        var result = RecordValidator.Validate(json, [RecordTestSchemas.Scalar("orderedAt", RecordFieldType.DateTime)]);

        // Assert
        AssertPathError(result, "orderedAt");
    }

    [TestCase("paid", RecordFieldType.Boolean, "\"true\"")]
    [TestCase("paid", RecordFieldType.Boolean, "1")]
    [TestCase("title", RecordFieldType.String, "123")]
    [TestCase("customerId", RecordFieldType.Identifier, "\"not-a-uuid\"")]
    [TestCase("customerId", RecordFieldType.Identifier, "\"01950000000070008000000000000001\"")]
    [TestCase("attachment", RecordFieldType.File, "\"file.pdf\"")]
    [TestCase("attachment", RecordFieldType.File, "{}")]
    public void Validate_StrictScalarAndFileRules_FailsWithoutCoercion(string name, RecordFieldType type, string rawValue)
    {
        // Arrange
        var json = $$"""{"{{name}}":{{rawValue}}}""";

        // Act
        var result = RecordValidator.Validate(json, [RecordTestSchemas.Scalar(name, type)]);

        // Assert
        AssertPathError(result, name);
    }

    [Test]
    public void Validate_MultipleErrorsAcrossRootObjectAndArray_CollectsEveryPath()
    {
        // Arrange
        const string json = """
            {
                "id": "bad",
                "total": "42",
                "paid": "yes",
                "attachment": "blob",
                "address": { "city": 99 },
                "items": [null, { "sku": 123, "price": "free" }]
            }
            """;

        // Act
        var result = RecordValidator.Validate(json, RecordTestSchemas.OrderFields());

        // Assert
        AssertAllPaths(result, "id", "total", "paid", "attachment", "address.city", "items[0]", "items[1].sku", "items[1].price");
    }

    private static void AssertPathError(Result<ValidatedRecord> result, string expectedPath)
    {
        result.IsFailed.ShouldBeTrue();
        var error = result.Errors[0].ShouldBeOfType<ValidationError>();
        error.Path.ShouldBe(expectedPath);
        error.Code.ShouldBe(ProblemDetailsConstants.DataValidationFailed);
    }

    private static void AssertAllPaths(Result<ValidatedRecord> result, params string[] expectedPaths)
    {
        result.IsFailed.ShouldBeTrue();
        var paths = result.Errors.OfType<ValidationError>().Select(GetPath).ToArray();
        paths.ShouldBe(expectedPaths);
    }

    private static string? GetPath(ValidationError error) => error.Path;
}