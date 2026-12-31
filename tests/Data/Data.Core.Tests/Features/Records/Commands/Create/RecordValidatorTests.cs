using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Commands.Create;

[TestFixture]
public class RecordValidatorTests
{
    private const string ValidAllTypesJson = """
        {
            "title": "Invoice 1",
            "total": 199.95,
            "paid": true,
            "orderedAt": "2026-03-15T14:30:00+02:00",
            "customerId": "01950000-0000-7000-8000-000000000010",
            "attachment": null,
            "address": { "city": "Kyiv", "zip": "01001" },
            "items": [{ "sku": "DESK", "price": 199.95 }]
        }
        """;

    private const string SystemAndUnknownFieldsJson = """
        {
            "eTag": "999",
            "createdAt": "bad-date",
            "updatedAt": 123,
            "extraRoot": "ignored",
            "title": "Desk",
            "address": { "city": "Kyiv", "extraNested": 1 },
            "items": [{ "sku": "A1", "extraItem": true }]
        }
        """;

    private const string AllNullFieldsJson = """
        {
            "title": null,
            "total": null,
            "paid": null,
            "orderedAt": null,
            "customerId": null,
            "attachment": null,
            "address": null,
            "items": null
        }
        """;

    [Test]
    public void Validate_ValidAllTypesWithOmittedId_GeneratesVersion7IdAndPreservesKnownFields()
    {
        // Arrange
        var fields = RecordTestSchemas.OrderFields();

        // Act
        var result = RecordValidator.Validate(Read(ValidAllTypesJson), fields);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldNotBe(Guid.Empty);
        result.Value.Id.Version.ShouldBe(7);
        result.Value.Data["total"]!["$numberDecimal"]!.Value<string>().ShouldBe("199.95");
        result.Value.Data["orderedAt"]!["$date"]!.Value<string>().ShouldBe("2026-03-15T12:30:00Z");
    }

    [Test]
    public void Validate_ValidSuppliedId_UsesSuppliedIdAndStripsIdFromData()
    {
        // Arrange
        const string supplied = "01950000-0000-7000-8000-000000000099";
        var json = $$"""{"id":"{{supplied}}","title":"Desk"}""";

        // Act
        var result = RecordValidator.Validate(Read(json), [RecordTestSchemas.Scalar("title", RecordFieldType.String)]);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(Guid.ParseExact(supplied, "D"));
        result.Value.Data.ContainsKey("id").ShouldBeFalse();
    }

    [TestCase("null")]
    [TestCase("\"00000000-0000-0000-0000-000000000000\"")]
    [TestCase("\"01950000000070008000000000000001\"")]
    [TestCase("\"{01950000-0000-7000-8000-000000000001}\"")]
    [TestCase("\" 01950000-0000-7000-8000-000000000001 \"")]
    [TestCase("42")]
    public void Validate_InvalidId_FailsAtIdPath(string rawId)
    {
        // Arrange
        var json = $$"""{"id":{{rawId}},"title":"Desk"}""";

        // Act
        var result = RecordValidator.Validate(Read(json), [RecordTestSchemas.Scalar("title", RecordFieldType.String)]);

        // Assert
        AssertSingleErrorAt(result, "id");
    }

    [Test]
    public void Validate_SystemAndUnknownFieldsAtEveryDepth_AreIgnoredAndStripped()
    {
        // Arrange
        var fields = RecordTestSchemas.OrderFields();

        // Act
        var result = RecordValidator.Validate(Read(SystemAndUnknownFieldsJson), fields);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        AssertStripped(result.Value.Data);
    }

    [Test]
    public void Validate_AllFieldsNull_Succeeds()
    {
        // Arrange
        var fields = RecordTestSchemas.OrderFields();

        // Act
        var result = RecordValidator.Validate(Read(AllNullFieldsJson), fields);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Data["attachment"]!.Type.ShouldBe(JTokenType.Null);
    }

    private static JObject Read(string json) => RecordTestSchemas.Read(json);

    private static void AssertSingleErrorAt(Result<ValidatedRecord> result, string expectedPath)
    {
        result.IsFailed.ShouldBeTrue();
        var error = result.Errors[0].ShouldBeOfType<ValidationError>();
        error.Path.ShouldBe(expectedPath);
        error.Code.ShouldBe(ProblemDetailsConstants.DataValidationFailed);
    }

    private static void AssertStripped(JObject data)
    {
        data.ContainsKey("eTag").ShouldBeFalse();
        data.ContainsKey("createdAt").ShouldBeFalse();
        data.ContainsKey("updatedAt").ShouldBeFalse();
        data.ContainsKey("extraRoot").ShouldBeFalse();
        ((JObject)data["address"]!).ContainsKey("extraNested").ShouldBeFalse();
        ((JObject)((JArray)data["items"]!)[0]).ContainsKey("extraItem").ShouldBeFalse();
    }
}