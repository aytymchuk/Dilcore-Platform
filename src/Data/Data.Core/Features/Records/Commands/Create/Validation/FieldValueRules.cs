using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

/// <summary>Reads the values that the database keeps with a type of their own.</summary>
internal static partial class FieldValueRules
{
    private const int StandardUuidLength = 36;

    public static bool TryReadNumber(JToken token, out decimal number)
    {
        number = 0;
        var isNumber = token.Type is JTokenType.Integer or JTokenType.Float;
        var text = isNumber ? Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture) : null;

        return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
    }

    public static bool TryReadDateTime(JToken token, out DateTimeOffset value)
    {
        value = default;
        var text = token.Type == JTokenType.String ? token.Value<string>() : null;
        var isIsoText = text is { } && IsoDateTime().IsMatch(text);

        return isIsoText && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
    }

    public static bool TryReadUuid(JToken token, out Guid id)
    {
        id = Guid.Empty;
        var text = token.Type == JTokenType.String ? token.Value<string>() : null;

        return text is { Length: StandardUuidLength } && Guid.TryParseExact(text, "D", out id);
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d{1,9})?(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex IsoDateTime();
}