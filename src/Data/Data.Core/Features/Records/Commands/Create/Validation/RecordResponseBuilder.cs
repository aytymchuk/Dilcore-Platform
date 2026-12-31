using System.Globalization;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

public static class RecordResponseBuilder
{
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public static string Build(
        Guid id,
        string eTag,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        string storedJson,
        IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var body = CreateSystemFields(id, eTag, createdAt, updatedAt);
        var projected = Project(ParseStored(storedJson), fields);
        foreach (var property in projected.Properties())
        {
            body[property.Name] = property.Value;
        }

        return body.ToString(Formatting.None);
    }

    private static JObject CreateSystemFields(Guid id, string eTag, DateTimeOffset createdAt, DateTimeOffset updatedAt) =>
        new()
        {
            [RecordSystemFields.Id] = id.ToString("D"),
            [RecordSystemFields.ETag] = eTag,
            [RecordSystemFields.CreatedAt] = FormatTimestamp(createdAt),
            [RecordSystemFields.UpdatedAt] = FormatTimestamp(updatedAt)
        };

    private static string FormatTimestamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);

    private static JObject ParseStored(string json)
    {
        using var reader = RecordJson.CreateReader(json);
        return JObject.Load(reader);
    }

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
            JObject nested => Project(nested, field.Fields ?? []),
            JArray items => ProjectItems(items, field),
            _ => value.DeepClone()
        };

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