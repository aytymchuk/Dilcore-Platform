using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;

/// <summary>Reads the bases of a definition and the definitions based on it.</summary>
public class InheritanceReader
{
    private readonly IEntityDefinitionRepository _repository;

    public InheritanceReader(IEntityDefinitionRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// The chain that starts at <paramref name="baseId"/>. A base that cannot be read leaves the chain
    /// incomplete, and <c>Storage</c> then says why, so that a change can refuse to go on.
    /// </summary>
    public async Task<(BaseChain Chain, Result Storage)> ReadBasesAsync(
        Guid entityId, Guid? baseId, CancellationToken cancellationToken)
    {
        var storage = new Result();
        var chain = await BaseChainWalker.WalkAsync(entityId, baseId, FindAsync);
        return (chain, storage);

        async Task<EntityDefinition?> FindAsync(Guid id)
        {
            var read = await _repository.GetByIdAsync(id, cancellationToken);
            storage.WithReasons(read.Reasons);
            return read.ValueOrDefault;
        }
    }

    /// <summary>
    /// The family of a saved definition, for a change that has to check names: a missing base is skipped, and
    /// a storage failure fails. A definition that does not exist has no family.
    /// </summary>
    public async Task<Result<EntityFamily>> ReadFamilyAsync(Guid entityId, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(entityId, cancellationToken);
        if (entity.IsFailed)
        {
            return entity.ToResult<EntityFamily>();
        }

        if (entity.Value is { } found)
        {
            return await ReadAroundAsync(found, cancellationToken);
        }

        return Result.Ok(EntityFamily.None);
    }

    /// <summary>The family of a definition that is about to be created: it only has bases.</summary>
    public async Task<Result<EntityFamily>> ReadNewFamilyAsync(Guid? baseId, CancellationToken cancellationToken)
    {
        // The new entity has no id yet, so no base can be the entity itself.
        var (chain, storage) = await ReadBasesAsync(Guid.Empty, baseId, cancellationToken);
        if (storage.IsFailed)
        {
            return storage.ToResult<EntityFamily>();
        }

        return Result.Ok(new EntityFamily(chain.Bases, []));
    }

    /// <summary>The definitions based on this one at every level, nearest level first, then by name.</summary>
    public async Task<Result<IReadOnlyList<EntityDefinition>>> ReadDerivedAsync(
        Guid entityId, CancellationToken cancellationToken)
    {
        var below = await ReadDerivedAsync([entityId], cancellationToken);
        if (below.IsFailed)
        {
            return below.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        return Result.Ok(below.Value[entityId]);
    }

    /// <summary>The same for several definitions at once, with one read for each level.</summary>
    public async Task<Result<IReadOnlyDictionary<Guid, IReadOnlyList<EntityDefinition>>>> ReadDerivedAsync(
        IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken)
    {
        var found = await ReadAllBelowAsync(entityIds, cancellationToken);
        if (found.IsFailed)
        {
            return found.ToResult<IReadOnlyDictionary<Guid, IReadOnlyList<EntityDefinition>>>();
        }

        var byBase = found.Value.ToLookup(BaseIdOf);
        return Result.Ok<IReadOnlyDictionary<Guid, IReadOnlyList<EntityDefinition>>>(
            entityIds.Distinct().ToDictionary(Same, BelowOf));

        IReadOnlyList<EntityDefinition> BelowOf(Guid id) => DerivedTree.Below(id, byBase);
    }

    private async Task<Result<EntityFamily>> ReadAroundAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        var (chain, storage) = await ReadBasesAsync(entity.Id, entity.ExtendsEntityId, cancellationToken);
        if (storage.IsFailed)
        {
            return storage.ToResult<EntityFamily>();
        }

        var derived = await ReadDerivedAsync(entity.Id, cancellationToken);
        if (derived.IsFailed)
        {
            return derived.ToResult<EntityFamily>();
        }

        return Result.Ok(new EntityFamily(chain.Bases, derived.Value));
    }

    // No definition is asked about twice, so a chain that loops ends.
    private async Task<Result<List<EntityDefinition>>> ReadAllBelowAsync(
        IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken)
    {
        var asked = new HashSet<Guid>();
        var found = new List<EntityDefinition>();
        var level = Result.Ok(entityIds.Where(asked.Add).ToList());
        while (level.ValueOrDefault is { Count: > 0 } baseIds)
        {
            level = await ReadLevelAsync(baseIds, asked, found, cancellationToken);
        }

        return level.IsFailed ? level.ToResult<List<EntityDefinition>>() : Result.Ok(found);
    }

    // Adds the definitions based on the given ones, and answers those to ask about next.
    private async Task<Result<List<Guid>>> ReadLevelAsync(
        List<Guid> baseIds, HashSet<Guid> asked, List<EntityDefinition> found, CancellationToken cancellationToken)
    {
        var read = await _repository.GetByExtendsEntityIdsAsync(baseIds, cancellationToken);
        if (read.IsFailed)
        {
            return read.ToResult<List<Guid>>();
        }

        found.AddRange(read.Value);
        return Result.Ok(read.Value.Select(IdOf).Where(asked.Add).ToList());
    }

    private static Guid Same(Guid id) => id;

    private static Guid IdOf(EntityDefinition entity) => entity.Id;

    private static Guid BaseIdOf(EntityDefinition entity) => entity.ExtendsEntityId.GetValueOrDefault();
}