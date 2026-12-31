using System.Text.Json;
using Newtonsoft.Json.Linq;
using Shouldly;

namespace Dilcore.Data.Contracts.Tests;

[TestFixture]
public class JObjectJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new JObjectJsonConverter() } };

    [Test]
    public void Deserialize_DatesAndDecimals_KeepsWhatWasSent()
    {
        // Act
        var record = JsonSerializer.Deserialize<JObject>(
            """{"at":"2026-05-01T12:00:00+02:00","total":1.10}""", Options)!;

        // Assert
        record["at"]!.Type.ShouldBe(JTokenType.String);
        JsonSerializer.Serialize(record, Options).ShouldBe("""{"at":"2026-05-01T12:00:00+02:00","total":1.10}""");
    }

    [TestCase("[]")]
    [TestCase("42")]
    [TestCase("{broken")]
    [TestCase("""{"title":"a"}{"title":"b"}""")]
    [TestCase("""{"title":"a","title":"b"}""")]
    [TestCase("""{"total":1e400}""")]
    [TestCase("""{"total":NaN}""")]
    public void Deserialize_AnythingButOneObject_Throws(string json)
    {
        // Act & Assert
        Should.Throw<JsonException>(Read);

        void Read() => JsonSerializer.Deserialize<JObject>(json, Options);
    }

    [Test]
    public void Deserialize_TooDeep_Throws()
    {
        // Arrange
        var json = string.Concat(Enumerable.Repeat("{\"a\":", 70)) + "1" + new string('}', 70);

        // Act & Assert
        Should.Throw<JsonException>(Read);

        void Read() => JsonSerializer.Deserialize<JObject>(json, Options);
    }
}