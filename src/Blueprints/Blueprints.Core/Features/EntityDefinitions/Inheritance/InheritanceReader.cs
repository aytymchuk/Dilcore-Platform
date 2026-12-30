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
        var seen = new HashSet<Guid> { entityId };
        var derived = new List<EntityDefinition>();
        var level = await ReadLevelAsync([entityId], seen, cancellationToken);
        while (level.ValueOrDefault is { Count: > 0 } found)
        {
            derived.AddRange(found);
            level = await ReadLevelAsync(found.Select(IdOf).ToList(), seen, cancellationToken);
        }

        return level.IsFailed ? level : Result.Ok<IReadOnlyList<EntityDefinition>>(derived);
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

    // The definitions directly based on the given ones that are not listed yet.
    private async Task<Result<IReadOnlyList<EntityDefinition>>> ReadLevelAsync(
        IReadOnlyList<Guid> baseIds, HashSet<Guid> seen, CancellationToken cancellationToken)
    {
        var reads = new List<Result<IReadOnlyList<EntityDefinition>>>();
        foreach (var baseId in baseIds)
        {
            reads.Add(await _repository.GetByExtendsEntityIdAsync(baseId, cancellationToken));
        }

        if (reads.FirstOrDefault(IsFailed) is { } failed)
        {
            return failed;
        }

        return Result.Ok<IReadOnlyList<EntityDefinition>>(Unseen(reads.SelectMany(ValueOf), seen));
    }

    private static bool IsFailed(Result<IReadOnlyList<EntityDefinition>> read) => read.IsFailed;

    private static IReadOnlyList<EntityDefinition> ValueOf(Result<IReadOnlyList<EntityDefinition>> read) => read.Value;

    private static List<EntityDefinition> Unseen(IEnumerable<EntityDefinition> found, HashSet<Guid> seen)
    {
        return found.Where(IsNew).OrderBy(NameOf, StringComparer.OrdinalIgnoreCase).ToList();

        bool IsNew(EntityDefinition entity) => seen.Add(entity.Id);
    }

    private static Guid IdOf(EntityDefinition entity) => entity.Id;

    private static string NameOf(EntityDefinition entity) => entity.DisplayName;
}