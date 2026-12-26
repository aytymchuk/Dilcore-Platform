using AutoMapper;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Domain.Abstractions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.MultiTenant.Orleans.Extensions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Orleans.Storage;

namespace Dilcore.Blueprints.Actors.Storage;

public sealed class BlueprintDefinitionStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMapper _mapper;
    private readonly ILogger<BlueprintDefinitionStorage> _logger;
    private readonly ITenantContextResolver _tenantContextResolver;

    private static readonly Dictionary<Type, IStateStorageHandler> Handlers = new()
    {
        [typeof(EntityDefinitionState)] = new StateStorageHandler<EntityDefinitionState, EntityDefinition, IEntityDefinitionRepository>(
            ReadDefinitionAsync,
            StoreDefinitionAsync,
            DeleteDefinitionAsync)
    };

    public BlueprintDefinitionStorage(
        IServiceScopeFactory scopeFactory,
        IMapper mapper,
        ILogger<BlueprintDefinitionStorage> logger,
        ITenantContextResolver tenantContextResolver)
    {
        _scopeFactory = scopeFactory;
        _mapper = mapper;
        _logger = logger;
        _tenantContextResolver = tenantContextResolver;
    }

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var handler = ResolveHandler(typeof(T));
        var id = ResolveEntityId(grainId);

        _logger.LogReadingState(typeof(T).Name, id);

        var result = await ReadFromStoreAsync(handler, id);
        ApplyReadResult(typeof(T).Name, id, grainState, result);
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var handler = ResolveHandler(typeof(T));
        var id = ResolveEntityId(grainId);

        _logger.LogWritingState(typeof(T).Name, id);

        var domainEntity = handler.MapToDomain(_mapper, grainState.State!);
        var result = await WriteToStoreAsync(handler, domainEntity);
        ApplyWriteResult(typeof(T).Name, id, grainState, result);
    }

    public async Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var handler = ResolveHandler(typeof(T));
        var id = ResolveEntityId(grainId);

        _logger.LogClearingState(typeof(T).Name, id);

        var result = await DeleteFromStoreAsync(handler, id);
        ApplyClearResult(typeof(T).Name, id, grainState, result);
    }

    private async Task<Result<BaseDomain?>> ReadFromStoreAsync(IStateStorageHandler handler, Guid id)
    {
        using var scope = _scopeFactory.CreateScope();
        return await handler.ReadAsync(scope.ServiceProvider, _mapper, id);
    }

    private async Task<Result<BaseDomain>> WriteToStoreAsync(IStateStorageHandler handler, BaseDomain domainEntity)
    {
        using var scope = _scopeFactory.CreateScope();
        return await handler.WriteAsync(scope.ServiceProvider, _mapper, domainEntity);
    }

    private async Task<Result> DeleteFromStoreAsync(IStateStorageHandler handler, Guid id)
    {
        using var scope = _scopeFactory.CreateScope();
        return await handler.DeleteAsync(scope.ServiceProvider, id);
    }

    private void ApplyReadResult<T>(string stateTypeName, Guid id, IGrainState<T> grainState, Result<BaseDomain?> result)
    {
        ThrowIfFailed(result, stateTypeName, id, "read", _logger.LogReadStateError);

        if (result.Value is null)
        {
            _logger.LogStateNotFoundForRead(stateTypeName, id);
            SetMissingState(grainState);
            return;
        }

        SetLoadedState(grainState, result.Value);
        _logger.LogStateLoaded(stateTypeName, id);
    }

    private void ApplyWriteResult<T>(string stateTypeName, Guid id, IGrainState<T> grainState, Result<BaseDomain> result)
    {
        ThrowIfFailed(result, stateTypeName, id, "write", _logger.LogWriteStateError);
        SetLoadedState(grainState, result.Value);
        _logger.LogStateWritten(stateTypeName, id);
    }

    private void ApplyClearResult<T>(string stateTypeName, Guid id, IGrainState<T> grainState, Result result)
    {
        ThrowIfFailed(result, stateTypeName, id, "clear", _logger.LogClearStateError);
        SetMissingState(grainState);
    }

    private void SetLoadedState<T>(IGrainState<T> grainState, BaseDomain value)
    {
        grainState.State = _mapper.Map<T>(value);
        grainState.RecordExists = true;
        grainState.ETag = value.ETag.ToString();
    }

    private static void SetMissingState<T>(IGrainState<T> grainState)
    {
        grainState.State = Activator.CreateInstance<T>();
        grainState.RecordExists = false;
        grainState.ETag = null;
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

    private static Task<Result<EntityDefinition?>> ReadDefinitionAsync(IEntityDefinitionRepository repository, Guid id) =>
        repository.GetByIdAsync(id);

    private static Task<Result<EntityDefinition>> StoreDefinitionAsync(IEntityDefinitionRepository repository, EntityDefinition entity) =>
        repository.StoreAsync(entity);

    private static Task<Result> DeleteDefinitionAsync(IEntityDefinitionRepository repository, Guid id) =>
        repository.DeleteAsync(id);

    private static string GetErrorMessage(IError error) => error.Message;

    private Guid ResolveEntityId(GrainId grainId)
    {
        var tenantId = TenantGrainIdentity.GetTenantId(grainId);
        EnsureTenantMatches(tenantId);
        return TenantGrainIdentity.GetEntityId(grainId);
    }

    private void EnsureTenantMatches(Guid keyTenantId)
    {
        if (!_tenantContextResolver.TryResolve(out var tenantContext) || tenantContext is null)
        {
            throw new TenantNotResolvedException("Tenant context is required to persist an entity definition.");
        }

        EnsureMatchingTenant(keyTenantId, tenantContext.Id);
    }

    private static void EnsureMatchingTenant(Guid keyTenantId, Guid contextTenantId)
    {
        if (keyTenantId != contextTenantId)
        {
            throw new InvalidOperationException("Grain tenant does not match the current tenant.");
        }
    }

    private static IStateStorageHandler ResolveHandler(Type stateType)
    {
        if (!Handlers.TryGetValue(stateType, out var handler))
        {
            throw new InvalidOperationException($"No storage handler registered for state type '{stateType.Name}'.");
        }

        return handler;
    }
}