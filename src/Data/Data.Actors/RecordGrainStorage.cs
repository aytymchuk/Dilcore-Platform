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

    // The key does not say which entity the record is of, so the read made on activation finds nothing.
    // The grain names the entity and reads again.
    public Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var state = (RecordState)(object)grainState.State!;
        var isNamed = state.EntitySchemaName.Length > 0;

        return isNamed ? FillAsync(grainId.GetGuidKey(out _), state) : Task.CompletedTask;
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var id = grainId.GetGuidKey(out _);
        var state = (RecordState)(object)grainState.State!;

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var inserted = await repository.InsertAsync(new InsertRecordRequest(
            state.EntitySchemaName, id, state.ETag, state.CreatedAt, state.UpdatedAt, state.Record));
        ThrowIfTaken(inserted);
        ThrowIfFailed(inserted, "write");

        state.Record = inserted.Value;
        grainState.RecordExists = true;
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) =>
        throw new NotSupportedException("A record cannot be deleted yet.");

    private async Task FillAsync(Guid id, RecordState state)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var found = await repository.FindAsync(state.EntitySchemaName, id);
        ThrowIfFailed(found, "read");
        Copy(found.Value, state);
    }

    private static void Copy(StoredRecord? stored, RecordState state)
    {
        if (stored is { })
        {
            state.ETag = stored.ETag;
            state.CreatedAt = stored.CreatedAt;
            state.UpdatedAt = stored.UpdatedAt;
            state.Record = stored.Record;
        }
    }

    private static void ThrowIfTaken(ResultBase result)
    {
        if (result.HasError<ConflictError>())
        {
            throw new InconsistentStateException("A record with this id is already stored.");
        }
    }

    private static void ThrowIfFailed(ResultBase result, string operation)
    {
        if (result.IsFailed)
        {
            throw new InvalidOperationException($"Failed to {operation} a record.");
        }
    }
}