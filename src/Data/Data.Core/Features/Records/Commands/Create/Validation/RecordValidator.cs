using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

public static class RecordValidator
{
    public static Result<ValidatedRecord> Validate(string? rawJson, IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var parsed = RecordJsonParser.Parse(rawJson);
        if (parsed.IsFailed)
        {
            return parsed.ToResult<ValidatedRecord>();
        }

        var errors = new List<ValidationError>();
        var id = RecordIdReader.Read(parsed.Value, errors);
        var data = new RecordFieldsValidator(errors).ValidateObject(parsed.Value, fields, string.Empty);

        return errors.Count > 0
            ? Result.Fail<ValidatedRecord>(errors)
            : Result.Ok(new ValidatedRecord(id, data));
    }
}