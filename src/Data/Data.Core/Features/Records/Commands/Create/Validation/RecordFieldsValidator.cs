using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.Results.Abstractions;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

internal sealed class RecordFieldsValidator
{
    private readonly List<ValidationError> _errors;

    public RecordFieldsValidator(List<ValidationError> errors)
    {
        _errors = errors;
    }

    public JObject ValidateObject(JObject source, IReadOnlyList<FieldDefinitionGrainDto> fields, string prefix)
    {
        var result = new JObject();
        foreach (var field in fields)
        {
            ValidateFieldIfPresent(source, result, field, prefix);
        }

        return result;
    }

    private void ValidateFieldIfPresent(
        JObject source,
        JObject result,
        FieldDefinitionGrainDto field,
        string prefix)
    {
        if (source.TryGetValue(field.SchemaName, StringComparison.Ordinal, out var value))
        {
            var path = RecordErrors.Join(prefix, field.SchemaName);
            result[field.SchemaName] = ValidateValue(value, field, path);
        }
    }

    private JToken ValidateValue(JToken value, FieldDefinitionGrainDto field, string path)
    {
        if (value.Type == JTokenType.Null)
        {
            return value;
        }

        return Enum.TryParse<RecordFieldType>(field.Type, true, out var type)
            ? ValidateTyped(value, field, type, path)
            : Fail(path, $"The field type {field.Type} is not supported.");
    }

    private JToken ValidateTyped(JToken value, FieldDefinitionGrainDto field, RecordFieldType type, string path) =>
        type switch
        {
            RecordFieldType.String => ValidateToken(value, JTokenType.String, "a string", path),
            RecordFieldType.Boolean => ValidateToken(value, JTokenType.Boolean, "a boolean", path),
            RecordFieldType.Number => ValidateNumber(value, path),
            RecordFieldType.DateTime => ValidateDateTime(value, path),
            RecordFieldType.Identifier => ValidateIdentifier(value, path),
            RecordFieldType.Object => ValidateNested(value, field, path, "The value must be an object."),
            RecordFieldType.Array => ValidateArray(value, field, path),
            _ => Fail(path, "A file field accepts only null.")
        };

    private JToken ValidateToken(JToken value, JTokenType expected, string description, string path) =>
        value.Type == expected ? value : Fail(path, $"The value must be {description}.");

    private JToken ValidateNumber(JToken value, string path) =>
        FieldValueRules.TryReadNumber(value, out var number)
            ? ExtendedJson.Number(number)
            : Fail(path, "The value must be a finite number.");

    private JToken ValidateDateTime(JToken value, string path) =>
        FieldValueRules.TryReadDateTime(value, out var date)
            ? ExtendedJson.Date(date)
            : Fail(path, "The value must be an ISO 8601 date and time with Z or an offset.");

    private JToken ValidateIdentifier(JToken value, string path) =>
        FieldValueRules.TryReadUuid(value, out var id)
            ? ExtendedJson.Uuid(id)
            : Fail(path, "The value must be a UUID in D format.");

    private JToken ValidateNested(JToken value, FieldDefinitionGrainDto field, string path, string refusal) =>
        value is JObject nested
            ? ValidateObject(nested, field.Fields ?? [], path)
            : Fail(path, refusal);

    private JToken ValidateArray(JToken value, FieldDefinitionGrainDto field, string path)
    {
        if (value is JArray items)
        {
            return ValidateItems(items, field, path);
        }

        return Fail(path, "The value must be an array of objects.");
    }

    private JArray ValidateItems(JArray items, FieldDefinitionGrainDto field, string path)
    {
        var result = new JArray();
        for (var index = 0; index < items.Count; index++)
        {
            result.Add(ValidateNested(items[index], field, $"{path}[{index}]", "The array item must be an object."));
        }

        return result;
    }

    private JValue Fail(string path, string message)
    {
        _errors.Add(RecordErrors.At(path, message));
        return JValue.CreateNull();
    }
}