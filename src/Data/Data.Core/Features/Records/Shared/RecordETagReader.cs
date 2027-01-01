using System.Globalization;
using Dilcore.Domain.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Shared;

internal static class RecordETagReader
{
    private const string Refusal = "The eTag is required, as the string a response has it.";

    public static long Read(string? text, List<ValidationError> errors)
    {
        if (long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var eTag))
        {
            return eTag;
        }

        errors.Add(RecordErrors.At(SystemFieldNames.ETag, Refusal));
        return 0;
    }
}