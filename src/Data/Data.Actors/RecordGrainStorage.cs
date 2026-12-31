using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

/// <summary>Passes a record grain's state to the repository, for the tenant of its key only.</summary>
public class RecordGrainStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITenantContextResolver _tenantContextResolver;

    public RecordGrainStorage(IServiceScopeFactory scopeFactory, ITenantContextResolver tenantContextResolver)
    {
        _scopeFactory = scopeFactory;
        _tenantContextResolver = tenantContextResolver;
    }

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var key = ReadKey(grainId);

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var exists = await repository.ExistsAsync(key.EntitySchemaName, key.RecordId);
        ThrowIfFailed(exists, "read");

        grainState.RecordExists = exists.Value;
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var key = ReadKey(grainId);
        var state = (RecordState)(object)grainState.State!;

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var inserted = await repository.InsertAsync(new InsertRecordRequest(
            key.EntitySchemaName, key.RecordId, state.ETag, state.CreatedAt, state.CreatedAt, state.DataJson));
        ThrowIfTaken(inserted);
        ThrowIfFailed(inserted, "write");

        grainState.RecordExists = true;
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState) =>
        throw new NotSupportedException("A record cannot be deleted yet.");

    private RecordGrainKey ReadKey(GrainId grainId)
    {
        var key = RecordGrainKey.Parse(grainId.Key.ToString());
        var isCurrent = _tenantContextResolver.TryResolve(out var tenant) && tenant?.Id == key.TenantId;
        if (isCurrent)
        {
            return key;
        }

        throw new InvalidOperationException("Grain tenant does not match the current tenant.");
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