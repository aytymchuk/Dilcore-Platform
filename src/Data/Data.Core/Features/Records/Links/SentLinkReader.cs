using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Results.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Links;

/// <summary>Reads the relationship fields of a request: a UUID or null, or an array of UUIDs.</summary>
internal sealed class SentLinkReader
{
    private readonly List<ValidationError> _errors;

    public SentLinkReader(List<ValidationError> errors)
    {
        _errors = errors;
    }

    public List<SentLink> Read(JObject body, IReadOnlyList<RelationshipFieldGrainDto> fields)
    {
        var links = new List<SentLink>();
        foreach (var field in fields)
        {
            AddIfSent(body, field, links);
        }

        return links;
    }

    private void AddIfSent(JObject body, RelationshipFieldGrainDto field, List<SentLink> links)
    {
        if (body.TryGetValue(field.Name, StringComparison.Ordinal, out var value))
        {
            links.Add(new SentLink(field, ReadIds(value, field)));
        }
    }

    private List<SentId> ReadIds(JToken value, RelationshipFieldGrainDto field)
    {
        var ids = new List<SentId>();
        if (value.Type == JTokenType.Null)
        {
            return ids;
        }

        if (field.IsMany)
        {
            ReadMany(value, field.Name, ids);
            return ids;
        }

        ReadOne(value, field.Name, ids);
        return ids;
    }

    private void ReadMany(JToken value, string name, List<SentId> ids)
    {
        if (value is JArray items)
        {
            ReadItems(items, name, ids);
            return;
        }

        _errors.Add(RecordErrors.At(name, "The value must be an array of record ids."));
    }

    private void ReadItems(JArray items, string name, List<SentId> ids)
    {
        for (var index = 0; index < items.Count; index++)
        {
            ReadOne(items[index], $"{name}[{index}]", ids);
        }
    }

    private void ReadOne(JToken value, string path, List<SentId> ids)
    {
        if (FieldValueRules.TryReadUuid(value, out var id))
        {
            ids.Add(new SentId(id, path));
            return;
        }

        _errors.Add(RecordErrors.At(path, "The value must be a record id: a UUID in D format."));
    }
}