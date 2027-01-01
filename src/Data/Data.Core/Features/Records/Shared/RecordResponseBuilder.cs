using System.Globalization;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Domain.Abstractions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Shared;

public static class RecordResponseBuilder
{
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public static JObject Build(
        Guid id,
        string eTag,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        JObject stored,
        IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var body = new JObject
        {
            [SystemFieldNames.Id] = id.ToString("D"),
            [SystemFieldNames.ETag] = eTag,
            [SystemFieldNames.CreatedAt] = FormatTimestamp(createdAt),
            [SystemFieldNames.UpdatedAt] = FormatTimestamp(updatedAt)
        };
        body.Merge(Project(stored, fields), new JsonMergeSettings { MergeNullValueHandling = MergeNullValueHandling.Merge });

        return body;
    }

    private static string FormatTimestamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);

    private static JObject Project(JObject stored, IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var result = new JObject();
        foreach (var field in fields)
        {
            result[field.SchemaName] = ProjectField(stored, field);
        }

        return result;
    }

    private static JToken ProjectField(JObject stored, FieldDefinitionGrainDto field) =>
        stored.TryGetValue(field.SchemaName, StringComparison.Ordinal, out var value)
            ? ProjectValue(value, field)
            : JValue.CreateNull();

    private static JToken ProjectValue(JToken value, FieldDefinitionGrainDto field) =>
        value switch
        {
            JArray items => ProjectItems(items, field),
            JObject nested when IsObject(field) => Project(nested, field.Fields ?? []),
            _ => ExtendedJson.Plain(value)
        };

    private static bool IsObject(FieldDefinitionGrainDto field) =>
        string.Equals(field.Type, nameof(FieldType.Object), StringComparison.OrdinalIgnoreCase);

    private static JArray ProjectItems(JArray items, FieldDefinitionGrainDto field)
    {
        var result = new JArray();
        foreach (var item in items)
        {
            result.Add(ProjectItem(item, field));
        }

        return result;
    }

    private static JToken ProjectItem(JToken item, FieldDefinitionGrainDto field) =>
        item is JObject nested ? Project(nested, field.Fields ?? []) : item.DeepClone();
}