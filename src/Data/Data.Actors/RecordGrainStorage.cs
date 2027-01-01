using Dilcore.Data.Core.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

/// <summary>Passes a record grain's state to the repository.</summary>
public class RecordGrainStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RecordGrainStorage(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    // The key does not say which entity the record is of. A second write is refused by the unique id instead.
    public Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) => Task.CompletedTask;

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var id = grainId.GetGuidKey(out _);
        var state = (RecordState)(object)grainState.State!;

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var inserted = await repository.InsertAsync(new InsertRecordRequest(
            state.EntitySchemaName, id, state.ETag, state.CreatedAt, state.CreatedAt, state.Record));
        ThrowIfTaken(inserted);
        ThrowIfFailed(inserted);

        state.Record = inserted.Value;
        grainState.RecordExists = true;
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) =>
        throw new NotSupportedException("A record cannot be deleted yet.");

    private static void ThrowIfTaken(ResultBase result)
    {
        if (result.HasError<ConflictError>())
        {
            throw new InconsistentStateException("A record with this id is already stored.");
        }
    }

    private static void ThrowIfFailed(ResultBase result)
    {
        if (result.IsFailed)
        {
            throw new InvalidOperationException("Failed to write a record.");
        }
    }
}