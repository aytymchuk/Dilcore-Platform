using System.Globalization;
using Dilcore.Data.Core.Abstractions;
using Dilcore.Domain.Abstractions;
using MongoDB.Bson;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Store;

/// <summary>
/// Turns a stored document back into the values it was written from, with the same Extended JSON markers.
/// The library's own output writes a UUID as <c>$binary</c> and an old date as <c>$numberLong</c>.
/// </summary>
internal static class BsonRecordReader
{
    private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss.FFF'Z'";

    private static readonly string[] SystemElements =
        [RecordDocumentFields.Id, SystemFieldNames.ETag, SystemFieldNames.CreatedAt, SystemFieldNames.UpdatedAt];

    public static StoredRecord Read(BsonDocument document)
    {
        var id = document[RecordDocumentFields.Id].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard);
        var record = new JObject { [SystemFieldNames.Id] = id.ToString("D") };
        foreach (var element in document.Where(IsField))
        {
            record[element.Name] = ReadValue(element.Value);
        }

        return new StoredRecord(
            document[SystemFieldNames.ETag].ToInt64(),
            ReadTimestamp(document[SystemFieldNames.CreatedAt]),
            ReadTimestamp(document[SystemFieldNames.UpdatedAt]),
            record);
    }

    private static bool IsField(BsonElement element) => SystemElements.Contains(element.Name) is false;

    private static DateTimeOffset ReadTimestamp(BsonValue value) => new(value.ToUniversalTime());

    private static JToken ReadValue(BsonValue value) =>
        value switch
        {
            BsonDocument nested => ReadObject(nested),
            BsonArray items => ReadArray(items),
            BsonDecimal128 number => Marker("$numberDecimal", ReadNumber(number)),
            BsonDateTime date => Marker("$date", date.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture)),
            BsonBinaryData binary => Marker("$uuid", binary.ToGuid(GuidRepresentation.Standard).ToString("D")),
            BsonString text => new JValue(text.Value),
            BsonBoolean flag => new JValue(flag.Value),
            BsonNull => JValue.CreateNull(),
            _ => throw new NotSupportedException($"A record cannot hold a value of type {value.BsonType}.")
        };

    private static JObject ReadObject(BsonDocument source)
    {
        var result = new JObject();
        foreach (var element in source)
        {
            result[element.Name] = ReadValue(element.Value);
        }

        return result;
    }

    private static JArray ReadArray(BsonArray source)
    {
        var result = new JArray();
        foreach (var item in source)
        {
            result.Add(ReadValue(item));
        }

        return result;
    }

    private static string ReadNumber(BsonDecimal128 number) =>
        Decimal128.ToDecimal(number.Value).ToString(CultureInfo.InvariantCulture);

    private static JObject Marker(string name, string value) => new() { [name] = value };
}