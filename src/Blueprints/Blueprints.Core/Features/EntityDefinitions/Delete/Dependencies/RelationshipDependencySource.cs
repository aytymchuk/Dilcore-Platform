using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Dependencies;

/// <summary>Relationships with other entities. One with itself goes away with the entity.</summary>
public class RelationshipDependencySource : IEntityDependencySource
{
    private readonly IEntityDefinitionRepository _repository;

    public RelationshipDependencySource(IEntityDefinitionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<Blocker>>> FindAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        var sides = entity.References.Where(PointsElsewhere).ToList();
        if (sides.Count == 0)
        {
            return Result.Ok<IReadOnlyList<Blocker>>([]);
        }

        return await DescribeAsync(entity, sides, cancellationToken);

        bool PointsElsewhere(EntityReference side) => side.RelatedEntityDefinitionId != entity.Id;
    }

    private async Task<Result<IReadOnlyList<Blocker>>> DescribeAsync(
        EntityDefinition entity, List<EntityReference> sides, CancellationToken cancellationToken)
    {
        var related = await _repository.GetByIdsAsync(sides.Select(RelatedIdOf).Distinct().ToList(), cancellationToken);
        if (related.IsFailed)
        {
            return related.ToResult<IReadOnlyList<Blocker>>();
        }

        var names = related.Value.ToDictionary(IdOf, NameOf);
        return Result.Ok<IReadOnlyList<Blocker>>(sides.Select(ToBlocker).ToList());

        Blocker ToBlocker(EntityReference side) => Describe(entity, side, names);
    }

    private static Blocker Describe(EntityDefinition entity, EntityReference side, Dictionary<Guid, string> names)
    {
        var relatedName = names.GetValueOrDefault(side.RelatedEntityDefinitionId, side.RelatedEntitySchemaName);

        return new Blocker(
            entity.IdOf(side),
            side.Name ?? relatedName,
            DependencyKinds.Relationship,
            side.RelatedEntityDefinitionId,
            relatedName);
    }

    private static Guid RelatedIdOf(EntityReference side) => side.RelatedEntityDefinitionId;

    private static Guid IdOf(EntityDefinition related) => related.Id;

    private static string NameOf(EntityDefinition related) => related.DisplayName;
}