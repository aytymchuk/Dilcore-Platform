using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Core.Features.Records.Links;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Domain.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Update;

/// <summary>Checks the <c>eTag</c> and the values sent. System fields and unknown names are dropped.</summary>
public class ValidateRecordChangesBehavior : IPipelineBehavior<UpdateRecordCommand, Result<JObject>>
{
    private readonly EntitySchemaContext _entity;
    private readonly UpdateRecordContext _context;
    private readonly RecordLinksContext _links;

    public ValidateRecordChangesBehavior(EntitySchemaContext entity, UpdateRecordContext context, RecordLinksContext links)
    {
        _entity = entity;
        _context = context;
        _links = links;
    }

    public Task<Result<JObject>> Handle(
        UpdateRecordCommand request,
        RequestHandlerDelegate<Result<JObject>> next,
        CancellationToken cancellationToken)
    {
        if (_entity.Schema is null)
        {
            return Task.FromResult(Result.Fail<JObject>(new UnexpectedError("Entity schema was not loaded.")));
        }

        var validated = Validate(request.Body, _entity.Schema);
        if (validated.IsFailed || _links.Errors.Count > 0)
        {
            return Task.FromResult(Result.Fail<JObject>([.. validated.Errors, .. _links.Errors]));
        }

        _links.AddOwnTo(validated.Value.Data);
        _context.Changes = validated.Value;
        return next(cancellationToken);
    }

    private static Result<ValidatedChanges> Validate(JObject body, EntityDefinitionGrainDto schema)
    {
        var errors = new List<ValidationError>();
        var eTag = RecordETagReader.Read(ETagOf(body), errors);
        var data = new RecordFieldsValidator(errors).ValidateObject(body, schema.Fields, string.Empty);

        return errors.Count > 0
            ? Result.Fail<ValidatedChanges>(errors)
            : Result.Ok(new ValidatedChanges(eTag, data));
    }

    // Only a string counts: a number is not how a response has it.
    private static string? ETagOf(JObject body)
    {
        var token = body.GetValue(SystemFieldNames.ETag, StringComparison.Ordinal);

        return token is { Type: JTokenType.String } ? token.Value<string>() : null;
    }
}