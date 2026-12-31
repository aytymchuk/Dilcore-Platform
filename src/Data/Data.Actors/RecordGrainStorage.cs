using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

/// <summary>Grain storage of one record, over the records repository. A record is only read and inserted.</summary>
public class RecordGrainStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITenantContextResolver _tenantContextResolver;

    public RecordGrainStorage(IServiceScopeFactory scopeFactory, ITenantContextResolver tenantContextResolver)
    {
        _scopeFactory = scopeFactory;
        _tenantContextResolver = tenantContextResolver;
    }

    // Another tenant reads nothing. The grain refuses its call, where the caller gets the reason.
    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var key = RecordGrainKey.Parse(grainId.Key.ToString());
        if (_tenantContextResolver.IsCurrentTenant(key.TenantId))
        {
            await LoadAsync(key, grainState);
        }
    }

    private async Task LoadAsync<T>(RecordGrainKey key, IGrainState<T> grainState)
    {
        var state = ToRecordState(grainState);

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var read = await repository.GetByIdAsync(key.EntitySchemaName, key.RecordId);
        ThrowIfFailed(read, "read");

        state.Record = read.Value;
        grainState.RecordExists = read.Value is { };
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var key = RecordGrainKey.Parse(grainId.Key.ToString());
        _tenantContextResolver.EnsureCurrentTenant(key.TenantId);
        var state = ToRecordState(grainState);

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var inserted = await repository.InsertAsync(ToInsertRequest(key, state));
        ThrowIfTaken(inserted);
        ThrowIfFailed(inserted, "write");

        state.Record = inserted.Value;
        grainState.RecordExists = true;
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) =>
        throw new NotSupportedException("A record cannot be deleted yet.");

    private static RecordState ToRecordState<T>(IGrainState<T> grainState) =>
        grainState.State as RecordState
        ?? throw new InvalidOperationException($"Record storage cannot hold {typeof(T).Name}.");

    private static InsertRecordRequest ToInsertRequest(RecordGrainKey key, RecordState state)
    {
        var record = state.Record ?? throw new InvalidOperationException("There is no record to write.");

        return new InsertRecordRequest(
            key.EntitySchemaName,
            key.RecordId,
            record.ETag,
            record.CreatedAt,
            record.UpdatedAt,
            record.DataJson,
            state.Fields);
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