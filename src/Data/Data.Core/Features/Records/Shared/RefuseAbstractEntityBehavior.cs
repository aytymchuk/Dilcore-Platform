using Dilcore.Results.Abstractions;
using FluentResults;
using MediatR;

namespace Dilcore.Data.Core.Features.Records.Shared;

public class RefuseAbstractEntityBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IEntityRecordRequest
{
    private readonly EntitySchemaContext _context;

    public RefuseAbstractEntityBehavior(EntitySchemaContext context)
    {
        _context = context;
    }

    public Task<Result<TResponse>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<TResponse>> next,
        CancellationToken cancellationToken)
    {
        if (_context.Schema is { IsAbstract: true } entity)
        {
            return Task.FromResult(Result.Fail<TResponse>(
                new ValidationError($"Cannot write a record of abstract entity '{entity.SchemaName}'.")));
        }

        return next(cancellationToken);
    }
}