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
        var related = await LoadUnknownAsync(entities, entities, cancellationToken);
        if (related.IsFailed)
        {
            return related;
        }

        return await DescribeWithFarAsync(entities, [.. entities, .. related.Value], cancellationToken);
    }

    // An entity in between is followed one step further, to name what is on the other side of it.
    private async Task<Result<IReadOnlyList<EntityDefinition>>> DescribeWithFarAsync(
        IReadOnlyList<EntityDefinition> entities,
        List<EntityDefinition> loaded,
        CancellationToken cancellationToken)
    {
        var between = loaded.Where(IsInBetween).ToList();
        var far = await LoadUnknownAsync(between, loaded, cancellationToken);
        if (far.IsFailed)
        {
            return far;
        }

        return Result.Ok<IReadOnlyList<EntityDefinition>>(DescribeAll(entities, [.. loaded, .. far.Value]));
    }

    // The entities that the sources refer to and that are not loaded yet.
    private async Task<Result<IReadOnlyList<EntityDefinition>>> LoadUnknownAsync(
        IReadOnlyList<EntityDefinition> sources,
        IReadOnlyList<EntityDefinition> loaded,
        CancellationToken cancellationToken)
    {
        var known = loaded.Select(IdOf).ToHashSet();
        var missing = sources.SelectMany(ReferencesOf).Select(RelatedIdOf).Distinct().Where(IsMissing).ToList();
        if (missing.Count == 0)
        {
            return Result.Ok<IReadOnlyList<EntityDefinition>>([]);
        }

        return await _repository.GetByIdsAsync(missing, cancellationToken);

        bool IsMissing(Guid id) => known.Contains(id) is false;
    }

    private static List<EntityDefinition> DescribeAll(
        IReadOnlyList<EntityDefinition> entities, IReadOnlyList<EntityDefinition> loaded)
    {
        var known = loaded.ToDictionary(IdOf);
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
            return WithOtherSide(entity, side, related, known);
        }

        return side with { Name = side.Name ?? side.RelatedEntitySchemaName };
    }

    private static EntityReference WithOtherSide(
        EntityDefinition entity,
        EntityReference side,
        EntityDefinition related,
        Dictionary<Guid, EntityDefinition> known)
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
                Description = other?.Description,
                LeadsTo = FindLeadsTo(related, other, known)
            }
        };
    }

    private static LinkedEntity? FindLeadsTo(
        EntityDefinition related, EntityReference? nearSide, Dictionary<Guid, EntityDefinition> known)
    {
        if (related.FindFarSide(nearSide) is { } far)
        {
            return FindLinked(far.RelatedEntityDefinitionId, known);
        }

        return null;
    }

    private static LinkedEntity? FindLinked(Guid id, Dictionary<Guid, EntityDefinition> known)
    {
        if (known.TryGetValue(id, out var target))
        {
            return new LinkedEntity(target.Id, target.DisplayName);
        }

        return null;
    }

    private static bool IsInBetween(EntityDefinition entity) => entity.IsInBetween();

    private static Guid IdOf(EntityDefinition entity) => entity.Id;

    private static IReadOnlyList<EntityReference> ReferencesOf(EntityDefinition entity) => entity.References;

    private static Guid RelatedIdOf(EntityReference side) => side.RelatedEntityDefinitionId;
}