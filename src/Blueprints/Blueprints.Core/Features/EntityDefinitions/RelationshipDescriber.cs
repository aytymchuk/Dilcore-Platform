using Dilcore.Blueprints.Core.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions;

/// <summary>
/// Adds to each relationship what the related entity holds: its display name and the texts of the other side.
/// A side without a name, saved before names existed, shows the related entity's name. Nothing is stored.
/// </summary>
public class RelationshipDescriber
{
    private readonly IEntityDefinitionRepository _repository;

    public RelationshipDescriber(IEntityDefinitionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<EntityDefinition>>> DescribeAsync(
        IReadOnlyList<EntityDefinition> entities, CancellationToken cancellationToken)
    {
        var related = await LoadRelatedAsync(entities, cancellationToken);
        if (related.IsFailed)
        {
            return related.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        return Result.Ok<IReadOnlyList<EntityDefinition>>(DescribeAll(entities, related.Value));
    }

    private async Task<Result<IReadOnlyList<EntityDefinition>>> LoadRelatedAsync(
        IReadOnlyList<EntityDefinition> entities, CancellationToken cancellationToken)
    {
        var loaded = entities.Select(IdOf).ToHashSet();
        var missing = entities.SelectMany(ReferencesOf).Select(RelatedIdOf).Distinct().Where(IsMissing).ToList();
        if (missing.Count == 0)
        {
            return Result.Ok<IReadOnlyList<EntityDefinition>>([]);
        }

        return await _repository.GetByIdsAsync(missing, cancellationToken);

        bool IsMissing(Guid id) => loaded.Contains(id) is false;
    }

    private static List<EntityDefinition> DescribeAll(
        IReadOnlyList<EntityDefinition> entities, IReadOnlyList<EntityDefinition> related)
    {
        var known = entities.Concat(related).ToDictionary(IdOf);
        return entities.Select(Describe).ToList();

        EntityDefinition Describe(EntityDefinition entity) => DescribeEntity(entity, known);
    }

    private static EntityDefinition DescribeEntity(
        EntityDefinition entity, Dictionary<Guid, EntityDefinition> known)
    {
        return entity.WithReferences(entity.References.Select(Describe));

        EntityReference Describe(EntityReference side) =>
            DescribeSide(entity, side, known) with { RelationshipId = entity.IdOf(side) };
    }

    private static EntityReference DescribeSide(
        EntityDefinition entity, EntityReference side, Dictionary<Guid, EntityDefinition> known)
    {
        if (known.TryGetValue(side.RelatedEntityDefinitionId, out var related))
        {
            return WithOtherSide(entity, side, related);
        }

        return side with { Name = side.Name ?? side.RelatedEntitySchemaName };
    }

    private static EntityReference WithOtherSide(
        EntityDefinition entity, EntityReference side, EntityDefinition related)
    {
        var other = related.References.FindCounterpart(side, entity.Id, entity.SchemaName);
        return side with
        {
            Name = side.Name ?? related.DisplayName,
            ReverseSchemaName = side.ReverseSchemaName ?? other?.SchemaName,
            Related = new RelatedSide
            {
                EntityDisplayName = related.DisplayName,
                Name = other is null ? null : other.Name ?? entity.DisplayName,
                Description = other?.Description
            }
        };
    }

    private static Guid IdOf(EntityDefinition entity) => entity.Id;

    private static IReadOnlyList<EntityReference> ReferencesOf(EntityDefinition entity) => entity.References;

    private static Guid RelatedIdOf(EntityReference side) => side.RelatedEntityDefinitionId;
}