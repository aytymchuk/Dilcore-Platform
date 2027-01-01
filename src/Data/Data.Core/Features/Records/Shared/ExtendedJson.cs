using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Shared;

/// <summary>The Extended JSON markers that tell the database the type of a value.</summary>
internal static class ExtendedJson
{
    private const string NumberMarker = "$numberDecimal";
    private const string DateMarker = "$date";
    private const string UuidMarker = "$uuid";
    private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss.FFF'Z'";

    public static JObject Number(decimal value) =>
        new() { [NumberMarker] = value.ToString(CultureInfo.InvariantCulture) };

    public static JObject Date(DateTimeOffset value) =>
        new() { [DateMarker] = value.UtcDateTime.ToString(DateFormat, CultureInfo.InvariantCulture) };

    public static JObject Uuid(Guid value) => new() { [UuidMarker] = value.ToString("D") };

    /// <summary>The plain value of a scalar, with or without a marker.</summary>
    public static JToken Plain(JToken value)
    {
        if (value is JObject { First: JProperty marker })
        {
            return marker.Name == NumberMarker ? new JRaw(marker.Value.ToString()) : marker.Value.DeepClone();
        }

        return value.DeepClone();
    }

    /// <summary>The plain value of anything stored, markers at every depth included.</summary>
    public static JToken PlainTree(JToken value) =>
        value switch
        {
            JObject marked when IsMarker(marked) => Plain(marked),
            JObject nested => PlainObject(nested),
            JArray items => PlainArray(items),
            _ => value.DeepClone()
        };

    // No schema name starts with a dollar sign, so no field is mistaken for a marker.
    private static bool IsMarker(JObject value) => value.First is JProperty first && first.Name.StartsWith('$');

    private static JObject PlainObject(JObject source)
    {
        var result = new JObject();
        foreach (var property in source.Properties())
        {
            result[property.Name] = PlainTree(property.Value);
        }

        return result;
    }

    private static JArray PlainArray(JArray source)
    {
        var result = new JArray();
        foreach (var item in source)
        {
            result.Add(PlainTree(item));
        }

        return result;
    }
}