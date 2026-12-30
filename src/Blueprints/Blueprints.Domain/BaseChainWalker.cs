using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Domain;

/// <summary>Follows the bases of an entity, nearest first.</summary>
public static class BaseChainWalker
{
    /// <summary>
    /// The chain that starts at <paramref name="baseId"/>. It is incomplete when a base is not found, or when
    /// the bases loop. <paramref name="entityId"/> is the entity itself, which cannot be its own base.
    /// </summary>
    public static async Task<BaseChain> WalkAsync(
        Guid entityId, Guid? baseId, Func<Guid, Task<EntityDefinition?>> findAsync)
    {
        var visited = new HashSet<Guid> { entityId };
        var bases = new List<EntityDefinition>();
        var next = baseId;
        while (next is { } id && visited.Add(id))
        {
            next = await AddBaseAsync(bases, id, findAsync);
        }

        return new BaseChain(bases, IsIncomplete: bases.Count < visited.Count - 1 || next is { });
    }

    // Returns the base of the added one.
    private static async Task<Guid?> AddBaseAsync(
        List<EntityDefinition> bases, Guid id, Func<Guid, Task<EntityDefinition?>> findAsync)
    {
        if (await findAsync(id) is { } found)
        {
            bases.Add(found);
            return found.ExtendsEntityId;
        }

        return null;
    }
}