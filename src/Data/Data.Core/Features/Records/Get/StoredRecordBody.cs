using System.Globalization;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Domain.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Get;

/// <summary>A record as it is stored, as plain JSON. The entity's current fields do not change it.</summary>
internal static class StoredRecordBody
{
    public static JObject Build(Guid id, RecordGrainResult stored)
    {
        var eTag = stored.ETag.ToString(CultureInfo.InvariantCulture);
        var body = RecordSystemFields.Create(id, eTag, stored.CreatedAt, stored.UpdatedAt);
        foreach (var field in stored.Record.Properties().Where(IsOwnField))
        {
            body[field.Name] = ExtendedJson.PlainTree(field.Value);
        }

        return body;
    }

    private static bool IsOwnField(JProperty field) => string.Equals(field.Name, SystemFieldNames.Id) is false;
}