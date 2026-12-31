using Dilcore.Data.Core.Features.Records.Commands.Create.Validation;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Behaviors;

public class ValidateRecordFieldsBehavior : IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>
{
    private readonly CreateRecordContext _context;

    public ValidateRecordFieldsBehavior(CreateRecordContext context)
    {
        _context = context;
    }

    public Task<Result<CreatedRecord>> Handle(
        CreateRecordCommand request,
        RequestHandlerDelegate<Result<CreatedRecord>> next,
        CancellationToken cancellationToken)
    {
        if (_context.Schema is null)
        {
            return Task.FromResult(Result.Fail<CreatedRecord>(new UnexpectedError("Entity schema was not loaded.")));
        }

        var validated = RecordValidator.Validate(request.RawJson, _context.Schema.Fields);
        if (validated.IsFailed)
        {
            return Task.FromResult(validated.ToResult<CreatedRecord>());
        }

        _context.ValidatedRecord = validated.Value;
        return next(cancellationToken);
    }
}