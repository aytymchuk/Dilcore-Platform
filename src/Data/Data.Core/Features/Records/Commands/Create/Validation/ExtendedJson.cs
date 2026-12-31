using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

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
}