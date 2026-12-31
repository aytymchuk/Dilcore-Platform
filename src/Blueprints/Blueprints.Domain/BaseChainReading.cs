using Dilcore.Blueprints.Domain.Entities;
using FluentResults;

namespace Dilcore.Blueprints.Domain;

/// <summary>Follows the bases of an entity through reads that can fail.</summary>
public static class BaseChainReading
{
    /// <summary>
    /// The chain that starts at <paramref name="baseId"/>. A base that cannot be read leaves the chain
    /// incomplete, and <c>Storage</c> then says why.
    /// </summary>
    public static async Task<(BaseChain Chain, Result Storage)> ReadAsync(
        Guid entityId, Guid? baseId, Func<Guid, Task<Result<EntityDefinition?>>> readAsync)
    {
        var storage = new Result();
        var chain = await BaseChainWalker.WalkAsync(entityId, baseId, FindAsync);
        return (chain, storage);

        async Task<EntityDefinition?> FindAsync(Guid id)
        {
            var read = await readAsync(id);
            storage.WithReasons(read.Reasons);
            return read.ValueOrDefault;
        }
    }
}