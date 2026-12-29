using MediatR;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

/// <summary>
/// Adds the related values to a returned definition. A command has already saved by then, so when they cannot
/// be read its success is returned without them. A query fails instead.
/// </summary>
public class DescribeRelationshipsBehavior<TRequest>
    : IPipelineBehavior<TRequest, Result<EntityDefinition>>
    where TRequest : notnull
{
    private readonly RelationshipDescriber _describer;

    private readonly ILogger<DescribeRelationshipsBehavior<TRequest>> _logger;

    public DescribeRelationshipsBehavior(
        RelationshipDescriber describer,
        ILogger<DescribeRelationshipsBehavior<TRequest>> logger)
    {
        _describer = describer;
        _logger = logger;
    }

    public async Task<Result<EntityDefinition>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        var result = await next(cancellationToken);
        if (result.IsSuccess)
        {
            return await DescribeAsync(request, result.Value, cancellationToken);
        }

        return result;
    }

    private async Task<Result<EntityDefinition>> DescribeAsync(
        TRequest request, EntityDefinition entity, CancellationToken cancellationToken)
    {
        var described = await _describer.DescribeAsync([entity], cancellationToken);
        if (described.IsSuccess)
        {
            return Result.Ok(described.Value[0]);
        }

        return ResultWithout(request, entity, described);
    }

    private Result<EntityDefinition> ResultWithout(
        TRequest request, EntityDefinition entity, Result<IReadOnlyList<EntityDefinition>> described)
    {
        if (request is ICommand<EntityDefinition>)
        {
            _logger.LogRelationshipsNotDescribed(entity.Id, described.Errors[0].Message);
            return Result.Ok(entity.WithRelationshipIds());
        }

        return described.ToResult<EntityDefinition>();
    }
}