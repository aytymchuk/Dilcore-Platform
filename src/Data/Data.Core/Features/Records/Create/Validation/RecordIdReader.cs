using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Domain.Abstractions;
using Dilcore.Results.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Create.Validation;

internal static class RecordIdReader
{
    public static Guid Read(JObject body, List<ValidationError> errors)
    {
        if (body.TryGetValue(SystemFieldNames.Id, StringComparison.Ordinal, out var token))
        {
            return ReadSent(token, errors);
        }

        return Guid.CreateVersion7();
    }

    private static Guid ReadSent(JToken token, List<ValidationError> errors)
    {
        var isId = FieldValueRules.TryReadUuid(token, out var id) && id != Guid.Empty;
        if (isId)
        {
            return id;
        }

        errors.Add(RecordErrors.At(SystemFieldNames.Id, "The id must be a non-empty UUID in D format."));
        return Guid.Empty;
    }
}