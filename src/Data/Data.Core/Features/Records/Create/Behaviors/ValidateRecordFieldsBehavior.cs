using Dilcore.Data.Core.Features.Records.Create.Validation;
using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Create.Behaviors;

public class ValidateRecordFieldsBehavior : IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>
{
    private readonly EntitySchemaContext _entity;
    private readonly CreateRecordContext _context;

    public ValidateRecordFieldsBehavior(EntitySchemaContext entity, CreateRecordContext context)
    {
        _entity = entity;
        _context = context;
    }

    public Task<Result<CreatedRecord>> Handle(
        CreateRecordCommand request,
        RequestHandlerDelegate<Result<CreatedRecord>> next,
        CancellationToken cancellationToken)
    {
        if (_entity.Schema is null)
        {
            return Task.FromResult(Result.Fail<CreatedRecord>(new UnexpectedError("Entity schema was not loaded.")));
        }

        var validated = RecordValidator.Validate(request.Record, _entity.Schema.Fields);
        if (validated.IsFailed)
        {
            return Task.FromResult(validated.ToResult<CreatedRecord>());
        }

        _context.ValidatedRecord = validated.Value;
        return next(cancellationToken);
    }
}