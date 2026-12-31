using Dilcore.MultiTenant.Abstractions;
using Orleans.Runtime;
using Orleans.Storage;

namespace Dilcore.Blueprints.Actors.Tests;

internal sealed class RecordingRelationshipStorage : IGrainStorage
{
    private readonly IGrainStorage _inner;

    public RecordingRelationshipStorage(IGrainStorage inner) => _inner = inner;

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        if (PendingStoreSpy.ConsumeSeed(tenantId) is { } seeded)
        {
            await ApplySeedAsync(stateName, grainId, grainState, tenantId, seeded);
            return;
        }

        await _inner.ReadStateAsync(stateName, grainId, grainState);
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        if (PendingStoreSpy.ConsumeWriteFailure(tenantId))
        {
            throw new InvalidOperationException("The relationship write failed.");
        }

        await RecordAndWriteAsync(stateName, grainId, grainState, tenantId);
    }

    public async Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        if (PendingStoreSpy.ConsumeClearFailure(tenantId))
        {
            throw new InvalidOperationException("The relationship clear failed.");
        }

        await PendingStoreSpy.WaitIfClearHeldAsync(tenantId);
        PendingStoreSpy.RecordClear(tenantId);
        await _inner.ClearStateAsync(stateName, grainId, grainState);
    }

    private async Task RecordAndWriteAsync<T>(
        string stateName,
        GrainId grainId,
        IGrainState<T> grainState,
        Guid tenantId)
    {
        if (grainState.State is EntityRelationshipGrainState relationshipState)
        {
            PendingStoreSpy.RecordWrite(tenantId, relationshipState.Pending);
        }

        await _inner.WriteStateAsync(stateName, grainId, grainState);
        ReplaceStateCopy(grainState);
    }

    // Reproduces detached-instance replacement so tests catch regressions if execution mutates a stale reference.
    private static void ReplaceStateCopy<T>(IGrainState<T> grainState)
    {
        if (grainState.State is EntityRelationshipGrainState relationshipState)
        {
            var copy = PendingStoreSpy.CloneOrNull(relationshipState.Pending);
            grainState.State = (T)(object)new EntityRelationshipGrainState { Pending = copy };
        }
    }

    private async Task ApplySeedAsync<T>(
        string stateName,
        GrainId grainId,
        IGrainState<T> grainState,
        Guid tenantId,
        PendingRelationshipChange seeded)
    {
        grainState.State = (T)(object)new EntityRelationshipGrainState { Pending = seeded };
        grainState.RecordExists = true;
        grainState.ETag = seeded.ChangeId.ToString();
        PendingStoreSpy.RecordWrite(tenantId, seeded);
        await _inner.WriteStateAsync(stateName, grainId, grainState);
    }
}