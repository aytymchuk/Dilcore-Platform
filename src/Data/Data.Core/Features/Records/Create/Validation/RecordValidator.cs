using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Create.Validation;

public static class RecordValidator
{
    public static Result<ValidatedRecord> Validate(JObject record, IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var errors = new List<ValidationError>();
        var id = RecordIdReader.Read(record, errors);
        var data = new RecordFieldsValidator(errors).ValidateObject(record, fields, string.Empty);

        return errors.Count > 0
            ? Result.Fail<ValidatedRecord>(errors)
            : Result.Ok(new ValidatedRecord(id, data));
    }
}