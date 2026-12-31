using Newtonsoft.Json;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

internal static class RecordJson
{
    public const int MaxDepth = 64;

    public static JsonTextReader CreateReader(string json) =>
        new(new StringReader(json))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
            MaxDepth = MaxDepth
        };
}