using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

public static class RecordJson
{
    public const int MaxDepth = 64;

    public static JsonTextReader CreateReader(string json) =>
        new(new StringReader(json))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
            MaxDepth = MaxDepth
        };

    /// <summary>Reads a record that was validated before.</summary>
    public static JObject Load(string json)
    {
        using var reader = CreateReader(json);
        return JObject.Load(reader);
    }
}