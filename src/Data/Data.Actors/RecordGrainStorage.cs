using Dilcore.Data.Core.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

/// <summary>Passes a record grain's state to the repository.</summary>
public class RecordGrainStorage : IGrainStorage
{
    private const string OutdatedMessage = "The record was changed since it was read.";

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
        var request = new WriteRecordRequest(
            state.EntitySchemaName, id, state.ETag, state.CreatedAt, state.UpdatedAt, state.Record);
        await WriteAsync(repository, request, state);
        grainState.RecordExists = true;
    }

    public async Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var id = grainId.GetGuidKey(out _);
        var state = (RecordState)(object)grainState.State!;

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var deleted = await repository.DeleteAsync(state.EntitySchemaName, id, state.ETag);
        ThrowIfRefused(deleted, "delete", OutdatedMessage);
        grainState.RecordExists = false;
    }

    // A new record has the first eTag. A later one replaces the record of the eTag before it.
    private static async Task WriteAsync(IRecordRepository repository, WriteRecordRequest request, RecordState state)
    {
        if (request.ETag == RecordState.FirstETag)
        {
            var inserted = await repository.InsertAsync(request);
            ThrowIfRefused(inserted, "write", "A record with this id is already stored.");
            state.Record = inserted.Value;
            return;
        }

        var updated = await repository.UpdateAsync(request);
        ThrowIfRefused(updated, "write", OutdatedMessage);
    }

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

    private static void ThrowIfRefused(ResultBase result, string operation, string refusal)
    {
        if (result.HasError<ConflictError>())
        {
            throw new InconsistentStateException(refusal);
        }

        ThrowIfFailed(result, operation);
    }

    private static void ThrowIfFailed(ResultBase result, string operation)
    {
        if (result.IsFailed)
        {
            throw new InvalidOperationException($"Failed to {operation} a record.");
        }
    }
}