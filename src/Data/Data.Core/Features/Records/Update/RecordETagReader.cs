using System.Globalization;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Domain.Abstractions;
using Dilcore.Results.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Update;

internal static class RecordETagReader
{
    private const string Refusal = "The eTag is required, as the string a response has it.";

    public static long Read(JObject body, List<ValidationError> errors)
    {
        var token = body.GetValue(SystemFieldNames.ETag, StringComparison.Ordinal);
        var text = token is { Type: JTokenType.String } ? token.Value<string>() : null;
        if (long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var eTag))
        {
            return eTag;
        }

        errors.Add(RecordErrors.At(SystemFieldNames.ETag, Refusal));
        return 0;
    }
}