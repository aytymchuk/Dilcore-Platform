using System.Text.Json;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Data.Core.Tests.Features.Records.Create;

namespace Dilcore.Data.Core.Tests.Features.Records.Shared;

[TestFixture]
public class RecordResponseBuilderTests
{
    [Test]
    public void Build_PartialStoredData_EmitsSystemFieldsFirstAndNullsOmittedAtEveryDepth()
    {
        // Arrange
        var id = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        var timestamp = new DateTimeOffset(2026, 3, 15, 12, 30, 45, 123, TimeSpan.Zero);
        var stored = RecordTestSchemas.Read(
            """{"title":"Desk","total":{"$numberDecimal":"49.5"},"address":{"city":"Kyiv"},"items":[{"sku":"A1"}]}""");

        // Act
        var json = RecordResponseBuilder.Build(id, "1", timestamp, timestamp.AddDays(1), stored, RecordTestSchemas.OrderFields()).ToString();

        // Assert
        using var document = JsonDocument.Parse(json);
        AssertSystemFields(document.RootElement, id);
        AssertProjectedFields(document.RootElement);
    }

    private static void AssertSystemFields(JsonElement root, Guid expectedId)
    {
        var names = root.EnumerateObject().Select(GetName).Take(4).ToArray();
        names.ShouldBe(["id", "eTag", "createdAt", "updatedAt"]);
        root.GetProperty("id").GetString().ShouldBe(expectedId.ToString("D"));
        root.GetProperty("eTag").ValueKind.ShouldBe(JsonValueKind.String);
        root.GetProperty("eTag").GetString().ShouldBe("1");
        root.GetProperty("createdAt").GetString().ShouldBe("2026-03-15T12:30:45.123Z");
        root.GetProperty("updatedAt").GetString().ShouldBe("2026-03-16T12:30:45.123Z");
    }

    private static void AssertProjectedFields(JsonElement root)
    {
        root.GetProperty("title").GetString().ShouldBe("Desk");
        root.GetProperty("total").GetDecimal().ShouldBe(49.5m);
        root.GetProperty("paid").ValueKind.ShouldBe(JsonValueKind.Null);
        root.GetProperty("attachment").ValueKind.ShouldBe(JsonValueKind.Null);
        root.GetProperty("address").GetProperty("city").GetString().ShouldBe("Kyiv");
        root.GetProperty("address").GetProperty("zip").ValueKind.ShouldBe(JsonValueKind.Null);
        root.GetProperty("items")[0].GetProperty("sku").GetString().ShouldBe("A1");
        root.GetProperty("items")[0].GetProperty("price").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    private static string GetName(JsonProperty property) => property.Name;
}