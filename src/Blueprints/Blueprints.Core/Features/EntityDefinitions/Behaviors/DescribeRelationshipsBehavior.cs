using MediatR;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

public sealed class DescribeRelationshipsBehavior<TRequest>
    : IPipelineBehavior<TRequest, Result<EntityDefinition>>
    where TRequest : notnull
{
    private readonly RelationshipDescriber _describer;

    public DescribeRelationshipsBehavior(RelationshipDescriber describer)
    {
        _describer = describer;
    }

    public async Task<Result<EntityDefinition>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<EntityDefinition>> next,
        CancellationToken cancellationToken)
    {
        var result = await next(cancellationToken);
        if (result.IsSuccess)
        {
            return await DescribeAsync(result.Value, cancellationToken);
        }

        return result;
    }

    private async Task<Result<EntityDefinition>> DescribeAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        var described = await _describer.DescribeAsync([entity], cancellationToken);
        if (described.IsFailed)
        {
            return described.ToResult<EntityDefinition>();
        }

        return Result.Ok(described.Value[0]);
    }
}