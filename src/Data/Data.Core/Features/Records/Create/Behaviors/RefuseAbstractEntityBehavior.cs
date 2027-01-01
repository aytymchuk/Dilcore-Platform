using Dilcore.Data.Core.Features.Records.Shared;
using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Create.Behaviors;

public class RefuseAbstractEntityBehavior : IPipelineBehavior<CreateRecordCommand, Result<CreatedRecord>>
{
    private readonly EntitySchemaContext _context;

    public RefuseAbstractEntityBehavior(EntitySchemaContext context)
    {
        _context = context;
    }

    public Task<Result<CreatedRecord>> Handle(
        CreateRecordCommand request,
        RequestHandlerDelegate<Result<CreatedRecord>> next,
        CancellationToken cancellationToken)
    {
        if (_context.Schema is { IsAbstract: true } entity)
        {
            return Task.FromResult(Result.Fail<CreatedRecord>(
                new ValidationError($"Cannot create a record of abstract entity '{entity.SchemaName}'.")));
        }

        return next(cancellationToken);
    }
}