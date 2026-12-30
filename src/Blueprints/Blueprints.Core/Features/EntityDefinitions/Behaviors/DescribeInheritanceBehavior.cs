using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;

/// <summary>
/// Adds to a returned definition its bases and the entities based on it. A base that cannot be read only marks
/// the answer as incomplete. When the derived entities cannot be read, a query fails, and a command, which has
/// already saved, returns its success without them.
/// </summary>
public class DescribeInheritanceBehavior<TRequest>
    : IPipelineBehavior<TRequest, Result<EntityDefinition>>
    where TRequest : notnull
{
    private readonly InheritanceReader _reader;
    private readonly RelationshipDescriber _describer;
    private readonly ILogger<DescribeInheritanceBehavior<TRequest>> _logger;

    public DescribeInheritanceBehavior(
        InheritanceReader reader,
        RelationshipDescriber describer,
        ILogger<DescribeInheritanceBehavior<TRequest>> logger)
    {
        _reader = reader;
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
        var derived = await _reader.ReadDerivedAsync(entity.Id, cancellationToken);
        var isQueryWithoutDerived = derived.IsFailed && request is not ICommand<EntityDefinition>;
        if (isQueryWithoutDerived)
        {
            return derived.ToResult<EntityDefinition>();
        }

        var chain = await ReadChainAsync(entity, cancellationToken);
        var inheritance = new EntityInheritance(chain, ToDerived(entity, derived), derived.IsFailed);
        return Result.Ok(entity with { Inheritance = inheritance });
    }

    // Each base is described as itself, so that its relationships are named as on its own page.
    private async Task<BaseChain> ReadChainAsync(EntityDefinition entity, CancellationToken cancellationToken)
    {
        var (chain, _) = await _reader.ReadBasesAsync(entity.Id, entity.ExtendsEntityId, cancellationToken);
        var described = await _describer.DescribeAsync(chain.Bases, cancellationToken);
        if (described.IsSuccess)
        {
            return chain with { Bases = described.Value };
        }

        _logger.LogBaseRelationshipsNotDescribed(entity.Id, described.Errors[0].Message);
        return chain with { Bases = chain.Bases.Select(Identify).ToList(), IsIncomplete = true };
    }

    private IReadOnlyList<DerivedDefinition> ToDerived(
        EntityDefinition entity, Result<IReadOnlyList<EntityDefinition>> derived)
    {
        if (derived.IsSuccess)
        {
            return derived.Value.Select(ToDerivedDefinition).ToList();
        }

        _logger.LogDerivedEntitiesNotRead(entity.Id, derived.Errors[0].Message);
        return [];
    }

    private static EntityDefinition Identify(EntityDefinition entity) => entity.WithRelationshipIds();

    private static DerivedDefinition ToDerivedDefinition(EntityDefinition entity) =>
        new(entity.Id, entity.DisplayName, entity.ExtendsEntityId, entity.References);
}