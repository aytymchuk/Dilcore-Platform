using Dilcore.Results.Abstractions;
using Dilcore.Tenancy.Core.Abstractions;
using Dilcore.Tenancy.Domain;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Tenancy.Actors.Storage;

public sealed class TenantGrainStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMapper _mapper;
    private readonly ILogger<TenantGrainStorage> _logger;

    public TenantGrainStorage(
        IServiceScopeFactory scopeFactory,
        IMapper mapper,
        ILogger<TenantGrainStorage> logger)
    {
        _scopeFactory = scopeFactory;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        EnsureTenantStateType<T>(grainState);

        var systemName = grainId.Key.ToString()!;
        _logger.LogReadingTenantState(systemName);

        var result = await LoadTenantAsync(systemName);
        ApplyReadResult(systemName, grainState, result);
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var systemName = grainId.Key.ToString()!;
        _logger.LogWritingTenantState(systemName);

        var tenantState = RequireTenantState<T>(grainState);
        var result = await StoreTenantAsync(tenantState);
        ApplyWriteResult(systemName, grainState, result);
    }

    public Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var systemName = grainId.Key.ToString()!;
        _logger.LogClearingTenantState(systemName);
        return Task.CompletedTask;
    }

    private async Task<FluentResults.Result<Tenant?>> LoadTenantAsync(string systemName)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        return await repository.GetBySystemNameAsync(systemName);
    }

    private async Task<FluentResults.Result<Tenant>> StoreTenantAsync(TenantState tenantState)
    {
        var tenant = _mapper.Map<Tenant>(tenantState);
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        return await repository.StoreAsync(tenant);
    }

    private void ApplyReadResult<T>(string systemName, IGrainState<T> grainState, FluentResults.Result<Tenant?> result)
    {
        ThrowIfFailed(result, systemName, "read", _logger.LogReadStateError);

        if (result.Value is null)
        {
            SetMissingState(grainState);
            _logger.LogTenantNotFoundForRead(systemName);
            return;
        }

        SetLoadedState(grainState, result.Value, result.Value.ETag);
        _logger.LogTenantStateLoaded(systemName);
    }

    private void ApplyWriteResult<T>(string systemName, IGrainState<T> grainState, FluentResults.Result<Tenant> result)
    {
        ThrowIfOutdated(result, systemName);
        ThrowIfDuplicateStorageIdentifier(result, systemName);
        ThrowIfFailed(result, systemName, "write", _logger.LogWriteStateError);
        SetLoadedState(grainState, result.Value, result.Value.ETag);
        _logger.LogTenantStateWritten(systemName);
    }

    private static void ThrowIfOutdated(FluentResults.ResultBase result, string systemName)
    {
        if (result.HasError<ConflictError>())
        {
            throw new InconsistentStateException($"Tenant '{systemName}' was changed by another write.");
        }
    }

    private static void ThrowIfDuplicateStorageIdentifier(FluentResults.ResultBase result, string systemName)
    {
        if (result.HasError<DuplicateStorageIdentifierError>())
        {
            throw new DuplicateStorageIdentifierException(
                $"Tenant '{systemName}' generated a storage identifier that already exists.");
        }
    }

    private static void EnsureTenantStateType<T>(IGrainState<T> grainState)
    {
        if (grainState.State is TenantState || typeof(T) == typeof(TenantState))
        {
            return;
        }

        throw new InvalidOperationException($"Expected TenantState but got {typeof(T).Name}");
    }

    private static TenantState RequireTenantState<T>(IGrainState<T> grainState)
    {
        if (grainState.State is TenantState tenantState)
        {
            return tenantState;
        }

        throw new InvalidOperationException($"Expected TenantState but got {typeof(T).Name}");
    }

    private void SetLoadedState<T>(IGrainState<T> grainState, Tenant tenant, long eTag)
    {
        grainState.State = _mapper.Map<T>(tenant);
        grainState.RecordExists = true;
        grainState.ETag = eTag.ToString();
    }

    private static void SetMissingState<T>(IGrainState<T> grainState)
    {
        grainState.State = Activator.CreateInstance<T>();
        grainState.RecordExists = false;
        grainState.ETag = null;
    }

    private static void ThrowIfFailed(
        FluentResults.ResultBase result,
        string systemName,
        string operation,
        Action<Exception?, string> logError)
    {
        if (result.IsSuccess)
        {
            return;
        }

        logError(null, systemName);
        throw new InvalidOperationException(
            $"Failed to {operation} state for tenant '{systemName}': {string.Join(", ", result.Errors.Select(GetErrorMessage))}");
    }

    private static string GetErrorMessage(IError error) => error.Message;
}