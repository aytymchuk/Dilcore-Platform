using System.Globalization;
using Dilcore.Domain.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Shared;

/// <summary>The fields that every record body starts with.</summary>
internal static class RecordSystemFields
{
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public static JObject Create(Guid id, string eTag, DateTimeOffset createdAt, DateTimeOffset updatedAt) =>
        new()
        {
            [SystemFieldNames.Id] = id.ToString("D"),
            [SystemFieldNames.ETag] = eTag,
            [SystemFieldNames.CreatedAt] = FormatTimestamp(createdAt),
            [SystemFieldNames.UpdatedAt] = FormatTimestamp(updatedAt)
        };

    private static string FormatTimestamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
}