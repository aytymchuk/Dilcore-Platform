using System.Globalization;
using Dilcore.Data.Domain;
using Dilcore.MongoDB.Abstractions.Json;
using MongoDB.Bson;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Store;

public static class RecordBsonConverter
{
    private const int DefaultMaxDepth = 64;

    public static readonly JsonBsonConversionOptions ConversionOptions = new()
    {
        InterpretExtendedJson = false,
        AllowDuplicateNames = false,
        MaxDepth = DefaultMaxDepth
    };

    private static readonly JsonLoadSettings LoadSettings = new()
    {
        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
        LineInfoHandling = LineInfoHandling.Ignore
    };

    public static BsonDocument ToBsonDocument(
        Guid id,
        long eTag,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        string dataJson,
        IReadOnlyList<RecordFieldSchema> fields)
    {
        var dataObject = ParseJsonObject(dataJson);
        var dataDocument = ConvertObject(dataObject, fields);

        return new BsonDocument
        {
            { RecordDocumentFields.Id, ToStandardUuid(id) },
            { RecordDocumentFields.ETag, new BsonInt64(eTag) },
            { RecordDocumentFields.CreatedAt, new BsonDateTime(createdAt.UtcDateTime) },
            { RecordDocumentFields.UpdatedAt, new BsonDateTime(updatedAt.UtcDateTime) },
            { RecordDocumentFields.Data, dataDocument }
        };
    }

    public static StoredRecord ToStoredRecord(BsonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var id = document[RecordDocumentFields.Id].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard);
        var eTag = document[RecordDocumentFields.ETag].AsInt64;
        var createdAt = ReadUtcTimestamp(document[RecordDocumentFields.CreatedAt]);
        var updatedAt = ReadUtcTimestamp(document[RecordDocumentFields.UpdatedAt]);
        var dataJson = ToDataJson(document[RecordDocumentFields.Data].AsBsonDocument);

        return new StoredRecord(id, eTag, createdAt, updatedAt, dataJson);
    }

    public static BsonBinaryData ToStandardUuid(Guid id) =>
        new(id, GuidRepresentation.Standard);

    public static JObject ParseJsonObject(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        using var stringReader = new StringReader(json);
        using var jsonReader = CreateJsonReader(stringReader);
        return ReadSingleObject(jsonReader);
    }

    public static string ToDataJson(BsonDocument dataDocument)
    {
        ArgumentNullException.ThrowIfNull(dataDocument);

        var jObject = BsonDocumentToJObject(dataDocument);
        return jObject.ToString(Formatting.None);
    }

    private static JsonTextReader CreateJsonReader(TextReader textReader) =>
        new(textReader)
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
            MaxDepth = ConversionOptions.MaxDepth
        };

    private static JObject ReadSingleObject(JsonTextReader reader)
    {
        var startsObject = reader.Read() && reader.TokenType == JsonToken.StartObject;
        if (startsObject)
        {
            var obj = JObject.Load(reader, LoadSettings);
            EnsureNoTrailingTokens(reader);
            return obj;
        }

        throw new JsonReaderException("Expected a JSON object.");
    }

    private static void EnsureNoTrailingTokens(JsonTextReader reader)
    {
        while (reader.Read())
        {
            ThrowIfNonCommentToken(reader.TokenType);
        }
    }

    private static void ThrowIfNonCommentToken(JsonToken tokenType)
    {
        if (tokenType == JsonToken.Comment)
        {
            return;
        }

        throw new JsonReaderException("Unexpected trailing JSON content.");
    }

    private static BsonDocument ConvertObject(JObject source, IReadOnlyList<RecordFieldSchema> fields)
    {
        var schemaByName = BuildSchemaLookup(fields);
        var document = new BsonDocument();
        foreach (var property in source.Properties())
        {
            AddConvertedProperty(document, property, schemaByName);
        }

        return document;
    }

    private static Dictionary<string, RecordFieldSchema> BuildSchemaLookup(IReadOnlyList<RecordFieldSchema> fields)
    {
        var lookup = new Dictionary<string, RecordFieldSchema>(fields.Count, StringComparer.Ordinal);
        foreach (var field in fields)
        {
            lookup[field.SchemaName] = field;
        }

        return lookup;
    }

    private static void AddConvertedProperty(
        BsonDocument target,
        JProperty property,
        Dictionary<string, RecordFieldSchema> schemaByName)
    {
        if (schemaByName.TryGetValue(property.Name, out var field))
        {
            target.Add(field.SchemaName, ConvertFieldValue(property.Value, field));
        }
    }

    private static BsonValue ConvertFieldValue(JToken token, RecordFieldSchema field)
    {
        if (token.Type == JTokenType.Null)
        {
            return BsonNull.Value;
        }

        return field.Type switch
        {
            RecordFieldType.String => new BsonString(ReadRequiredString(token)),
            RecordFieldType.Number => new BsonDecimal128(ReadDecimal128(token)),
            RecordFieldType.Boolean => new BsonBoolean(ReadBoolean(token)),
            RecordFieldType.DateTime => new BsonDateTime(ParseIsoUtcDateTime(ReadRequiredString(token))),
            RecordFieldType.Identifier => ToStandardUuid(ParseIdentifier(ReadRequiredString(token))),
            RecordFieldType.File => BsonNull.Value,
            RecordFieldType.Object => ConvertNestedObject(token, field.Fields),
            RecordFieldType.Array => ConvertNestedArray(token, field.Fields),
            _ => throw new InvalidOperationException($"Unsupported record field type '{field.Type}'.")
        };
    }

    private static BsonDocument ConvertNestedObject(JToken token, IReadOnlyList<RecordFieldSchema> fields)
    {
        if (token is JObject nestedObject)
        {
            return ConvertObject(nestedObject, fields);
        }

        throw new FormatException("Expected a JSON object for an Object field.");
    }

    private static BsonArray ConvertNestedArray(JToken token, IReadOnlyList<RecordFieldSchema> fields)
    {
        var jsonArray = token as JArray ?? throw new FormatException("Expected a JSON array for an Array field.");

        var bsonArray = new BsonArray(jsonArray.Count);
        foreach (var item in jsonArray)
        {
            bsonArray.Add(ConvertNestedObject(item, fields));
        }

        return bsonArray;
    }

    private static string ReadRequiredString(JToken token)
    {
        if (token.Type == JTokenType.String)
        {
            return token.Value<string>()!;
        }

        throw new FormatException("Expected a JSON string.");
    }

    private static Decimal128 ReadDecimal128(JToken token)
    {
        if (token.Type is JTokenType.Integer or JTokenType.Float)
        {
            var rawValue = ((JValue)token).Value;
            return new Decimal128(Convert.ToDecimal(rawValue, CultureInfo.InvariantCulture));
        }

        throw new FormatException("Expected a JSON number.");
    }

    private static bool ReadBoolean(JToken token)
    {
        if (token.Type == JTokenType.Boolean)
        {
            return token.Value<bool>();
        }

        throw new FormatException("Expected a JSON boolean.");
    }

    private static DateTime ParseIsoUtcDateTime(string text)
    {
        var styles = DateTimeStyles.RoundtripKind;
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, styles, out var parsed))
        {
            return parsed.UtcDateTime;
        }

        throw new FormatException("Expected an ISO 8601 date-time with UTC or explicit offset.");
    }

    private static Guid ParseIdentifier(string text)
    {
        if (Guid.TryParseExact(text, "D", out var id))
        {
            return id;
        }

        throw new FormatException("Expected a standard hyphenated UUID.");
    }

    private static DateTimeOffset ReadUtcTimestamp(BsonValue value) =>
        new(value.ToUniversalTime(), TimeSpan.Zero);

    private static JObject BsonDocumentToJObject(BsonDocument document)
    {
        var obj = new JObject();
        foreach (var element in document.Elements)
        {
            obj.Add(element.Name, BsonValueToJToken(element.Value));
        }

        return obj;
    }

    private static JToken BsonValueToJToken(BsonValue value)
    {
        return value.BsonType switch
        {
            BsonType.Null => JValue.CreateNull(),
            BsonType.String => new JValue(value.AsString),
            BsonType.Boolean => new JValue(value.AsBoolean),
            BsonType.Decimal128 => ToNumber(Decimal128.ToDecimal(value.AsDecimal128)),
            BsonType.Int32 => new JValue(value.AsInt32),
            BsonType.Int64 => new JValue(value.AsInt64),
            BsonType.Double => new JValue(value.AsDouble),
            BsonType.DateTime => new JValue(FormatUtcIso(value.ToUniversalTime())),
            BsonType.Binary => new JValue(value.AsBsonBinaryData.ToGuid(GuidRepresentation.Standard).ToString("D")),
            BsonType.Document => BsonDocumentToJObject(value.AsBsonDocument),
            BsonType.Array => BsonArrayToJArray(value.AsBsonArray),
            _ => throw new InvalidOperationException($"Unsupported BSON type '{value.BsonType}'.")
        };
    }

    // A whole number is answered as one, not as 5.0.
    private static JValue ToNumber(decimal number)
    {
        var isWhole = number.Scale == 0 && number is >= long.MinValue and <= long.MaxValue;
        return isWhole ? new JValue((long)number) : new JValue(number);
    }

    private static JArray BsonArrayToJArray(BsonArray bsonArray)
    {
        var array = new JArray();
        foreach (var element in bsonArray)
        {
            array.Add(BsonValueToJToken(element));
        }

        return array;
    }

    private static string FormatUtcIso(DateTime utcDateTime) =>
        utcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", CultureInfo.InvariantCulture);
}