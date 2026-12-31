using System.Collections.Concurrent;

namespace Dilcore.Blueprints.Actors.Tests;

/// <summary>Seeds and inspects persisted pending relationship changes in tests.</summary>
internal static class PendingStoreSpy
{
    private static readonly object Sync = new();
    private static readonly ConcurrentDictionary<Guid, PendingRelationshipChange> Seeded = new();
    private static readonly ConcurrentDictionary<Guid, PendingRelationshipChange?> Snapshots = new();
    private static readonly ConcurrentDictionary<Guid, TaskCompletionSource> ClearGates = new();
    private static readonly Dictionary<Guid, int> WriteFailures = new();
    private static readonly Dictionary<Guid, int> ClearFailures = new();

    public static void Seed(Guid tenantId, PendingRelationshipChange pending) =>
        Seeded[tenantId] = Clone(pending);

    public static PendingRelationshipChange? ConsumeSeed(Guid tenantId) =>
        Seeded.TryRemove(tenantId, out var pending) ? pending : null;

    public static void FailNextWrite(Guid tenantId, int count = 1) => SetCount(WriteFailures, tenantId, count);

    public static void FailNextClear(Guid tenantId, int count = 1) => SetCount(ClearFailures, tenantId, count);

    public static bool ConsumeWriteFailure(Guid tenantId) => ConsumeCount(WriteFailures, tenantId);

    public static bool ConsumeClearFailure(Guid tenantId) => ConsumeCount(ClearFailures, tenantId);

    public static void RecordWrite(Guid tenantId, PendingRelationshipChange? pending) =>
        Snapshots[tenantId] = pending is null ? null : Clone(pending);

    public static void RecordClear(Guid tenantId) => Snapshots[tenantId] = null;

    public static void HoldClear(Guid tenantId) =>
        ClearGates[tenantId] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public static void ReleaseClear(Guid tenantId)
    {
        if (ClearGates.TryRemove(tenantId, out var gate))
        {
            gate.TrySetResult();
        }
    }

    public static Task WaitIfClearHeldAsync(Guid tenantId) =>
        ClearGates.TryGetValue(tenantId, out var gate) ? gate.Task : Task.CompletedTask;

    public static PendingRelationshipChange? CloneOrNull(PendingRelationshipChange? source) =>
        source is null ? null : Clone(source);

    public static PendingRelationshipChange? GetSnapshot(Guid tenantId) =>
        Snapshots.TryGetValue(tenantId, out var snapshot) ? snapshot : null;

    public static void Reset()
    {
        ReleaseAllClearGates();
        Seeded.Clear();
        Snapshots.Clear();
        lock (Sync)
        {
            WriteFailures.Clear();
            ClearFailures.Clear();
        }
    }

    private static void ReleaseAllClearGates()
    {
        foreach (var tenantId in ClearGates.Keys.ToArray())
        {
            ReleaseClear(tenantId);
        }
    }

    private static void SetCount(Dictionary<Guid, int> counts, Guid tenantId, int count)
    {
        lock (Sync)
        {
            UpdateCount(counts, tenantId, count);
        }
    }

    private static bool ConsumeCount(Dictionary<Guid, int> counts, Guid tenantId)
    {
        lock (Sync)
        {
            return TryDecrement(counts, tenantId);
        }
    }

    private static void UpdateCount(Dictionary<Guid, int> counts, Guid tenantId, int count)
    {
        if (count <= 0)
        {
            counts.Remove(tenantId);
            return;
        }

        counts[tenantId] = count;
    }

    private static bool TryDecrement(Dictionary<Guid, int> counts, Guid tenantId)
    {
        if (counts.TryGetValue(tenantId, out var remaining) == false)
        {
            return false;
        }

        UpdateCount(counts, tenantId, remaining - 1);
        return true;
    }

    private static PendingRelationshipChange Clone(PendingRelationshipChange source) => new()
    {
        ChangeId = source.ChangeId,
        TenantId = source.TenantId,
        TenantName = source.TenantName,
        TenantStorageIdentifier = source.TenantStorageIdentifier,
        Kind = source.Kind,
        Phase = source.Phase,
        SourceEntityId = source.SourceEntityId,
        Steps = source.Steps.ToList(),
        ApplyAttempts = source.ApplyAttempts,
        RollbackAttempts = source.RollbackAttempts,
        CreatedAtUtc = source.CreatedAtUtc
    };
}