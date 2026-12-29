using System.Collections.Concurrent;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>The entities whose next save fails.</summary>
internal static class FailingWrites
{
    private static readonly ConcurrentDictionary<Guid, bool> Entities = new();

    public static void FailNext(Guid entityId) => Entities[entityId] = true;

    public static bool Take(Guid entityId) => Entities.TryRemove(entityId, out _);
}