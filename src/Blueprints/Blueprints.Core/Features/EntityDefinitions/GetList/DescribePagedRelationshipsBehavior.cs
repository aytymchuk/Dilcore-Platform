using MediatR;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;

public sealed class DescribePagedRelationshipsBehavior
    : IPipelineBehavior<GetEntityDefinitionsQuery, Result<PagedEntityDefinitions>>
{
    private readonly RelationshipDescriber _describer;

    public DescribePagedRelationshipsBehavior(RelationshipDescriber describer)
    {
        _describer = describer;
    }

    public async Task<Result<PagedEntityDefinitions>> Handle(
        GetEntityDefinitionsQuery request,
        RequestHandlerDelegate<Result<PagedEntityDefinitions>> next,
        CancellationToken cancellationToken)
    {
        var result = await next(cancellationToken);
        if (result.IsSuccess)
        {
            return await DescribeAsync(result.Value, cancellationToken);
        }

        return result;
    }

    private async Task<Result<PagedEntityDefinitions>> DescribeAsync(
        PagedEntityDefinitions page, CancellationToken cancellationToken)
    {
        var described = await _describer.DescribeAsync(page.Items, cancellationToken);
        if (described.IsFailed)
        {
            return described.ToResult<PagedEntityDefinitions>();
        }

        return Result.Ok(page with { Items = described.Value });
    }
}