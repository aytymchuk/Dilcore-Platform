using System.Collections.Concurrent;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>Tracks per-entity write failures, attempt counts, and optional write hooks.</summary>
internal static class FailingWrites
{
    private static readonly object Sync = new();
    private static readonly Dictionary<Guid, int> RemainingFailures = new();
    private static readonly Dictionary<Guid, int> RemainingClearFailures = new();
    private static readonly ConcurrentDictionary<Guid, int> AttemptCounts = new();
    private static readonly ConcurrentDictionary<Guid, Action> Hooks = new();

    public static void FailNext(Guid entityId) => FailNext(entityId, 1);

    public static void FailNext(Guid entityId, int count)
    {
        lock (Sync)
        {
            SetCount(RemainingFailures, entityId, count);
        }
    }

    public static void FailNextClear(Guid entityId, int count = 1)
    {
        lock (Sync)
        {
            SetCount(RemainingClearFailures, entityId, count);
        }
    }

    public static void OnWrite(Guid entityId, Action hook) => Hooks[entityId] = hook;

    public static int WriteAttempts(Guid entityId) =>
        AttemptCounts.TryGetValue(entityId, out var count) ? count : 0;

    public static void ResetAttempts(Guid entityId) => AttemptCounts.TryRemove(entityId, out _);

    public static void RecordAttempt(Guid entityId)
    {
        AttemptCounts.AddOrUpdate(entityId, 1, Increment);
        RunHookIfPresent(entityId);
    }

    public static bool Take(Guid entityId)
    {
        lock (Sync)
        {
            return ConsumeCount(RemainingFailures, entityId);
        }
    }

    public static bool TakeClear(Guid entityId)
    {
        lock (Sync)
        {
            return ConsumeCount(RemainingClearFailures, entityId);
        }
    }

    public static void Reset()
    {
        lock (Sync)
        {
            RemainingFailures.Clear();
            RemainingClearFailures.Clear();
        }

        AttemptCounts.Clear();
        Hooks.Clear();
    }

    private static void SetCount(Dictionary<Guid, int> counts, Guid entityId, int count)
    {
        if (count <= 0)
        {
            counts.Remove(entityId);
            return;
        }

        counts[entityId] = count;
    }

    private static bool ConsumeCount(Dictionary<Guid, int> counts, Guid entityId)
    {
        if (counts.TryGetValue(entityId, out var remaining) == false)
        {
            return false;
        }

        SetCount(counts, entityId, remaining - 1);
        return true;
    }

    private static void RunHookIfPresent(Guid entityId)
    {
        if (Hooks.TryRemove(entityId, out var hook))
        {
            hook();
        }
    }

    private static int Increment(Guid _, int current) => current + 1;
}