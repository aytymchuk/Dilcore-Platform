using Dilcore.Data.Domain;
using Dilcore.Results.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

internal static class RecordIdReader
{
    public static Guid Read(JObject body, List<ValidationError> errors)
    {
        if (body.TryGetValue(RecordSystemFields.Id, StringComparison.Ordinal, out var token))
        {
            return ReadSent(token, errors);
        }

        return Guid.CreateVersion7();
    }

    private static Guid ReadSent(JToken token, List<ValidationError> errors)
    {
        if (token.Type == JTokenType.String && IsNonEmptyUuid(token.Value<string>(), out var id))
        {
            return id;
        }

        errors.Add(RecordErrors.At(RecordSystemFields.Id, "The id must be a non-empty UUID in D format."));
        return Guid.Empty;
    }

    private static bool IsNonEmptyUuid(string? text, out Guid id) =>
        FieldValueRules.TryParseUuid(text, out id) && id != Guid.Empty;
}