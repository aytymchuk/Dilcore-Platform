using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

public static partial class FieldValueRules
{
    private const int StandardUuidLength = 36;
    private static readonly BigInteger MaxDecimalInteger = new(decimal.MaxValue);

    public static bool TryNormalizeNumber(JToken token, out JToken normalized)
    {
        normalized = token;
        return token.Type switch
        {
            JTokenType.Integer => TryNormalizeInteger(token, out normalized),
            JTokenType.Float => IsFiniteFloat(((JValue)token).Value),
            _ => false
        };
    }

    public static bool IsDateTime(JToken token)
    {
        var text = token.Type == JTokenType.String ? token.Value<string>() : null;
        return TryParseDateTime(text, out _);
    }

    public static bool TryParseDateTime(string? text, out DateTimeOffset value)
    {
        value = default;
        var isIsoText = text is { } && IsoDateTime().IsMatch(text);

        return isIsoText && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
    }

    public static bool IsIdentifier(JToken token) =>
        token.Type == JTokenType.String && TryParseUuid(token.Value<string>(), out _);

    public static bool TryParseUuid(string? text, out Guid id)
    {
        id = Guid.Empty;
        return text is { Length: StandardUuidLength } && Guid.TryParseExact(text, "D", out id);
    }

    private static bool TryNormalizeInteger(JToken token, out JToken normalized)
    {
        normalized = token;
        var raw = ((JValue)token).Value;
        if (raw is long)
        {
            return true;
        }

        if (raw is BigInteger big && BigInteger.Abs(big) <= MaxDecimalInteger)
        {
            normalized = new JValue((decimal)big);
            return true;
        }

        return false;
    }

    private static bool IsFiniteFloat(object? value) =>
        value switch
        {
            decimal => true,
            double number => double.IsFinite(number),
            _ => false
        };

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d{1,9})?(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex IsoDateTime();
}