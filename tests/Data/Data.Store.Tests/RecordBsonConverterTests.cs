using Dilcore.Data.Domain;
using Dilcore.Data.Core.Features.Records.Commands.Create.Validation;
using MongoDB.Bson;
using Newtonsoft.Json.Linq;
using Shouldly;

namespace Dilcore.Data.Store.Tests;

[TestFixture]
public class RecordBsonConverterTests
{
    private static readonly RecordFieldSchema[] AllTypesSchema =
    [
        new("title", RecordFieldType.String),
        new("amount", RecordFieldType.Number),
        new("isActive", RecordFieldType.Boolean),
        new("occurredAt", RecordFieldType.DateTime),
        new("externalId", RecordFieldType.Identifier),
        new("attachment", RecordFieldType.File),
        new("address", RecordFieldType.Object, [new("city", RecordFieldType.String)]),
        new("items", RecordFieldType.Array, [new("price", RecordFieldType.Number)])
    ];

    [Test]
    public void ToBsonDocument_AllSupportedFieldTypes_MapsToExpectedBsonTypes()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        var externalId = Guid.CreateVersion7();
        var now = new DateTimeOffset(2026, 5, 1, 10, 30, 15, 123, TimeSpan.Zero);
        var json = BuildSampleDataJson(externalId);

        // Act
        var doc = RecordBsonConverter.ToBsonDocument(recordId, 1L, now, now, json, AllTypesSchema);

        // Assert
        AssertRootSystemFields(doc, recordId, now);
        AssertConvertedDataFields(doc["data"].AsBsonDocument, externalId);
    }

    [Test]
    public void ToBsonDocument_ExtendedJsonLikeObjectAndIsoDateString_DoesNotInterpretExtendedJsonOrCoerceString()
    {
        // Arrange
        var schema = CreateExtendedJsonSchema();
        const string json = """{"rawDateText":"2026-05-01T10:00:00Z","payload":{"$oid":"507f1f77bcf86cd799439011"}}""";
        var now = new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero);

        // Act
        var doc = RecordBsonConverter.ToBsonDocument(Guid.CreateVersion7(), 1L, now, now, json, schema);

        // Assert
        var data = doc["data"].AsBsonDocument;
        data["rawDateText"].AsString.ShouldBe("2026-05-01T10:00:00Z");
        data["payload"].AsBsonDocument["$oid"].AsString.ShouldBe("507f1f77bcf86cd799439011");
    }

    [Test]
    public void ToStoredRecord_ValidDocument_RoundTripsValuesToStoredRecord()
    {
        // Arrange
        var recordId = Guid.CreateVersion7();
        var externalId = Guid.CreateVersion7();
        var now = new DateTimeOffset(2026, 5, 1, 10, 30, 15, 123, TimeSpan.Zero);
        var doc = RecordBsonConverter.ToBsonDocument(
            recordId, 1L, now, now, BuildSampleDataJson(externalId), AllTypesSchema);

        // Act
        var stored = RecordBsonConverter.ToStoredRecord(doc);

        // Assert
        stored.Id.ShouldBe(recordId);
        stored.ETag.ShouldBe(1L);
        stored.CreatedAt.ShouldBe(now);
        stored.UpdatedAt.ShouldBe(now);
        AssertRoundTrippedJson(stored.DataJson, externalId);
    }

    private static RecordFieldSchema[] CreateExtendedJsonSchema() =>
    [
        new("rawDateText", RecordFieldType.String),
        new("payload", RecordFieldType.Object, [new("$oid", RecordFieldType.String)])
    ];

    private static string BuildSampleDataJson(Guid externalId) =>
        $$"""
        {
          "title": "Invoice #1",
          "amount": 12345.67,
          "isActive": true,
          "occurredAt": "2026-05-01T12:30:00+02:00",
          "externalId": "{{externalId:D}}",
          "attachment": null,
          "address": { "city": "Berlin" },
          "items": [{ "price": 10 }]
        }
        """;

    private static void AssertRootSystemFields(BsonDocument doc, Guid recordId, DateTimeOffset now)
    {
        doc.Names.ShouldBe(["_id", "eTag", "createdAt", "updatedAt", "data"]);
        doc["_id"].ShouldBe(new BsonBinaryData(recordId, GuidRepresentation.Standard));
        doc["eTag"].BsonType.ShouldBe(BsonType.Int64);
        doc["eTag"].AsInt64.ShouldBe(1L);
        doc["createdAt"].BsonType.ShouldBe(BsonType.DateTime);
        doc["createdAt"].ToUniversalTime().ShouldBe(now.UtcDateTime);
        doc["updatedAt"].ToUniversalTime().ShouldBe(now.UtcDateTime);
    }

    private static void AssertConvertedDataFields(BsonDocument data, Guid externalId)
    {
        data["title"].AsString.ShouldBe("Invoice #1");
        data["amount"].BsonType.ShouldBe(BsonType.Decimal128);
        Decimal128.ToDecimal(data["amount"].AsDecimal128).ShouldBe(12345.67m);
        data["isActive"].AsBoolean.ShouldBeTrue();
        data["occurredAt"].BsonType.ShouldBe(BsonType.DateTime);
        data["occurredAt"].ToUniversalTime().ShouldBe(new DateTime(2026, 5, 1, 10, 30, 0, DateTimeKind.Utc));
        data["externalId"].ShouldBe(new BsonBinaryData(externalId, GuidRepresentation.Standard));
        data["attachment"].BsonType.ShouldBe(BsonType.Null);
        data["address"].AsBsonDocument["city"].AsString.ShouldBe("Berlin");
        data["items"].AsBsonArray[0].AsBsonDocument["price"].BsonType.ShouldBe(BsonType.Decimal128);
    }

    private static void AssertRoundTrippedJson(string dataJson, Guid externalId)
    {
        var parsed = RecordJson.Load(dataJson);
        parsed.Value<string>("title").ShouldBe("Invoice #1");
        parsed["amount"]!.Value<decimal>().ShouldBe(12345.67m);
        parsed.Value<bool>("isActive").ShouldBeTrue();
        parsed.Value<string>("occurredAt").ShouldBe("2026-05-01T10:30:00Z");
        parsed.Value<string>("externalId").ShouldBe(externalId.ToString("D"));
        parsed["attachment"]!.Type.ShouldBe(JTokenType.Null);
        parsed["address"]!["city"]!.Value<string>().ShouldBe("Berlin");
        parsed["items"]![0]!["price"]!.Value<decimal>().ShouldBe(10m);
    }

    [TestCase("""{"total":5}""", """{"total":5}""")]
    [TestCase("""{"total":5.50}""", """{"total":5.50}""")]
    public void ToStoredRecord_Number_KeepsWholeNumbersWhole(string sent, string expected)
    {
        // Arrange
        RecordFieldSchema[] fields = [new("total", RecordFieldType.Number)];
        var document = RecordBsonConverter.ToBsonDocument(
            Guid.CreateVersion7(), 1, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, sent, fields);

        // Act
        var stored = RecordBsonConverter.ToStoredRecord(document);

        // Assert
        stored.DataJson.ShouldBe(expected);
    }
}