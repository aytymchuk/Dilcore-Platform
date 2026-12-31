using Dilcore.Blueprints.Store.Entities;
using Dilcore.Blueprints.Store.Repositories;
using Dilcore.MultiTenant.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orleans.Storage;

namespace Dilcore.Blueprints.Actors.Storage;

public sealed class BlueprintRelationshipStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BlueprintRelationshipStorage> _logger;

    public BlueprintRelationshipStorage(
        IServiceScopeFactory scopeFactory,
        ILogger<BlueprintRelationshipStorage> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        EnsureSupportedStateType(typeof(T));
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        _logger.LogReadingState(typeof(T).Name, tenantId);

        var result = await ReadFromStoreAsync(tenantId);
        ApplyReadResult(typeof(T).Name, tenantId, grainState, result);
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        EnsureSupportedStateType(typeof(T));
        var relationshipState = (EntityRelationshipGrainState)(object)grainState.State!;
        if (relationshipState.Pending is null)
        {
            await ClearStateAsync(stateName, grainId, grainState);
            return;
        }

        await PersistPendingChangeAsync(typeof(T).Name, grainId, grainState, relationshipState.Pending);
    }

    public async Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        EnsureSupportedStateType(typeof(T));
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        _logger.LogClearingState(typeof(T).Name, tenantId);

        var result = await DeleteFromStoreAsync(tenantId);
        ApplyClearResult(typeof(T).Name, tenantId, grainState, result);
    }

    private async Task PersistPendingChangeAsync<T>(
        string stateTypeName,
        GrainId grainId,
        IGrainState<T> grainState,
        PendingRelationshipChange pending)
    {
        var tenantId = TenantGrainKey.ParseTenantId(grainId.Key.ToString());
        _logger.LogWritingState(stateTypeName, tenantId);

        var document = PendingRelationshipChangeMapper.ToDocument(tenantId, pending);
        var result = await WriteToStoreAsync(document);
        ApplyWriteResult(stateTypeName, tenantId, grainState, result);
    }

    private async Task<Result<PendingRelationshipChangeDocument?>> ReadFromStoreAsync(Guid tenantId)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPendingRelationshipChangeRepository>();
        return await repository.GetByTenantIdAsync(tenantId);
    }

    private async Task<Result<PendingRelationshipChangeDocument>> WriteToStoreAsync(
        PendingRelationshipChangeDocument document)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPendingRelationshipChangeRepository>();
        return await repository.StoreAsync(document);
    }

    private async Task<Result> DeleteFromStoreAsync(Guid tenantId)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPendingRelationshipChangeRepository>();
        return await repository.DeleteAsync(tenantId);
    }

    private void ApplyReadResult<T>(
        string stateTypeName,
        Guid tenantId,
        IGrainState<T> grainState,
        Result<PendingRelationshipChangeDocument?> result)
    {
        ThrowIfFailed(result, stateTypeName, tenantId, "read", _logger.LogReadStateError);
        if (result.Value is null)
        {
            _logger.LogStateNotFoundForRead(stateTypeName, tenantId);
            SetEmptyState(grainState);
            return;
        }

        SetLoadedState(grainState, result.Value);
        _logger.LogStateLoaded(stateTypeName, tenantId);
    }

    private void ApplyWriteResult<T>(
        string stateTypeName,
        Guid tenantId,
        IGrainState<T> grainState,
        Result<PendingRelationshipChangeDocument> result)
    {
        ThrowIfFailed(result, stateTypeName, tenantId, "write", _logger.LogWriteStateError);
        SetLoadedState(grainState, result.Value);
        _logger.LogStateWritten(stateTypeName, tenantId);
    }

    private void ApplyClearResult<T>(
        string stateTypeName,
        Guid tenantId,
        IGrainState<T> grainState,
        Result result)
    {
        ThrowIfFailed(result, stateTypeName, tenantId, "clear", _logger.LogClearStateError);
        SetEmptyState(grainState);
    }

    private static void SetLoadedState<T>(IGrainState<T> grainState, PendingRelationshipChangeDocument document)
    {
        var loaded = new EntityRelationshipGrainState { Pending = PendingRelationshipChangeMapper.ToState(document) };
        grainState.State = (T)(object)loaded;
        grainState.RecordExists = true;
        grainState.ETag = document.ChangeId.ToString();
    }

    private static void SetEmptyState<T>(IGrainState<T> grainState)
    {
        grainState.State = (T)(object)new EntityRelationshipGrainState();
        grainState.RecordExists = false;
        grainState.ETag = null;
    }

    private static void EnsureSupportedStateType(Type stateType)
    {
        var isSupported = stateType == typeof(EntityRelationshipGrainState);
        if (isSupported)
        {
            return;
        }

        throw new InvalidOperationException($"No storage handler registered for state type '{stateType.Name}'.");
    }

    private static void ThrowIfFailed(
        ResultBase result,
        string stateTypeName,
        Guid id,
        string operation,
        Action<Exception?, string, Guid> logError)
    {
        if (result.IsSuccess)
        {
            return;
        }

        logError(null, stateTypeName, id);
        throw new InvalidOperationException(
            $"Failed to {operation} {stateTypeName} '{id}': {string.Join(", ", result.Errors.Select(GetErrorMessage))}");
    }

    private static string GetErrorMessage(IError error) => error.Message;
}