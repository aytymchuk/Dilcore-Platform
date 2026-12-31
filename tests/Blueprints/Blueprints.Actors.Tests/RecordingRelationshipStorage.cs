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

    public Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        if (PendingStoreSpy.ConsumeWriteFailure(tenantId))
        {
            throw new InvalidOperationException("The relationship write failed.");
        }

        if (grainState.State is EntityRelationshipGrainState relationshipState)
        {
            PendingStoreSpy.RecordWrite(tenantId, relationshipState.Pending);
        }

        return _inner.WriteStateAsync(stateName, grainId, grainState);
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        if (PendingStoreSpy.ConsumeClearFailure(tenantId))
        {
            throw new InvalidOperationException("The relationship clear failed.");
        }

        PendingStoreSpy.RecordClear(tenantId);
        return _inner.ClearStateAsync(stateName, grainId, grainState);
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