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
        var fails = grainId.TryGetGuidKey(out var entityId, out _) && FailingWrites.Take(entityId);
        if (fails)
        {
            throw new InvalidOperationException("The save failed.");
        }

        return _inner.WriteStateAsync(stateName, grainId, grainState);
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) =>
        _inner.ClearStateAsync(stateName, grainId, grainState);
}