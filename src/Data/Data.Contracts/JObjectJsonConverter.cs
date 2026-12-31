using System.Text.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Contracts;

/// <summary>Lets the API and its client carry a record as a <see cref="JObject"/>.</summary>
public class JObjectJsonConverter : System.Text.Json.Serialization.JsonConverter<JObject>
{
    private static readonly JsonLoadSettings LoadSettings = new()
    {
        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
    };

    public override JObject Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return Load(document.RootElement.GetRawText());
        }

        throw new System.Text.Json.JsonException("A record must be a JSON object.");
    }

    public override void Write(Utf8JsonWriter writer, JObject value, JsonSerializerOptions options) =>
        writer.WriteRawValue(value.ToString(Formatting.None));

    // Dates stay the text that was sent, and numbers keep their precision.
    private static JObject Load(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal
        };

        try
        {
            return JObject.Load(reader, LoadSettings);
        }
        catch (Newtonsoft.Json.JsonException exception)
        {
            throw new System.Text.Json.JsonException(exception.Message, exception);
        }
    }
}