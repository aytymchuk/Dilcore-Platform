using Orleans.Runtime;
using Orleans.Storage;

namespace Dilcore.Blueprints.Actors.Tests;

internal sealed class FailingGrainStorage : IGrainStorage
{
    private readonly IGrainStorage _inner;

    public FailingGrainStorage(IGrainStorage inner) => _inner = inner;

    public Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) =>
        _inner.ReadStateAsync(stateName, grainId, grainState);

    public Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        if (ShouldFailWrite(grainId))
        {
            throw new InvalidOperationException("The save failed.");
        }

        return _inner.WriteStateAsync(stateName, grainId, grainState);
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        if (ShouldFailClear(grainId))
        {
            throw new InvalidOperationException("The clear failed.");
        }

        return _inner.ClearStateAsync(stateName, grainId, grainState);
    }

    private static bool ShouldFailWrite(GrainId grainId)
    {
        if (grainId.TryGetGuidKey(out var entityId, out _) == false)
        {
            return false;
        }

        FailingWrites.RecordAttempt(entityId);
        return FailingWrites.Take(entityId);
    }

    private static bool ShouldFailClear(GrainId grainId) =>
        grainId.TryGetGuidKey(out var entityId, out _) && FailingWrites.TakeClear(entityId);
}