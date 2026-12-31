using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;

/// <summary>
/// Adds to each listed definition the entities based on it. When they cannot be read, the list is still
/// returned, and each item is marked as incomplete.
/// </summary>
public class DescribePagedDerivedBehavior
    : IPipelineBehavior<GetEntityDefinitionsQuery, Result<PagedEntityDefinitions>>
{
    private readonly InheritanceReader _reader;
    private readonly ILogger<DescribePagedDerivedBehavior> _logger;

    public DescribePagedDerivedBehavior(InheritanceReader reader, ILogger<DescribePagedDerivedBehavior> logger)
    {
        _reader = reader;
        _logger = logger;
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
        var derived = await _reader.ReadDerivedAsync(page.Items.Select(IdOf).ToList(), cancellationToken);
        if (derived.IsFailed)
        {
            _logger.LogListedDerivedEntitiesNotRead(derived.Errors[0].Message);
            return Result.Ok(page with { Items = page.Items.Select(MarkIncomplete).ToList() });
        }

        return Result.Ok(page with { Items = page.Items.Select(WithDerived).ToList() });

        EntityDefinition WithDerived(EntityDefinition entity) =>
            entity with { Inheritance = Listed(derived.Value[entity.Id]) };
    }

    private static EntityInheritance Listed(IReadOnlyList<EntityDefinition> derived) =>
        EntityInheritance.None with { Derived = derived.Select(Name).ToList() };

    private static EntityDefinition MarkIncomplete(EntityDefinition entity) =>
        entity with { Inheritance = EntityInheritance.None with { IsDerivedIncomplete = true } };

    // A row only names them, so their relationships are left out.
    private static DerivedDefinition Name(EntityDefinition entity) => new(entity.Id, entity.DisplayName, entity.ExtendsEntityId, []);

    private static Guid IdOf(EntityDefinition entity) => entity.Id;
}