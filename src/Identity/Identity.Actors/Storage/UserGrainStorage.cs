using Dilcore.Identity.Core.Abstractions;
using Dilcore.Identity.Domain;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Storage;

namespace Dilcore.Identity.Actors.Storage;

/// <summary>
/// Orleans grain storage provider that persists UserGrain state via IUserRepository.
/// </summary>
public sealed class UserGrainStorage : IGrainStorage
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMapper _mapper;
    private readonly ILogger<UserGrainStorage> _logger;

    public UserGrainStorage(
        IServiceScopeFactory scopeFactory,
        IMapper mapper,
        ILogger<UserGrainStorage> logger)
    {
        _scopeFactory = scopeFactory;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task ReadStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var identityId = grainId.Key.ToString()!;
        _logger.LogReadingUserState(identityId);

        var result = await LoadUserAsync(identityId);
        ApplyReadResult(identityId, grainState, result);
    }

    public async Task WriteStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var identityId = grainId.Key.ToString()!;
        _logger.LogWritingUserState(identityId);

        var userState = RequireUserState<T>(grainState);
        var result = await StoreUserAsync(userState);
        ApplyWriteResult(identityId, grainState, result);
    }

    public async Task ClearStateAsync<T>(string stateName, GrainId grainId, IGrainState<T> grainState)
    {
        var identityId = grainId.Key.ToString()!;
        _logger.LogClearingUserState(identityId);

        var userState = RequireUserState<T>(grainState);
        if (string.IsNullOrEmpty(userState.IdentityId))
        {
            _logger.LogInvalidUserId(identityId);
            return;
        }

        await DeleteUserStateAsync(identityId, grainState, userState);
    }

    private async Task<FluentResults.Result<User?>> LoadUserAsync(string identityId)
    {
        using var scope = _scopeFactory.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        return await userRepository.GetByIdentityIdAsync(identityId);
    }

    private async Task<FluentResults.Result<User>> StoreUserAsync(UserState userState)
    {
        var user = _mapper.Map<User>(userState);
        using var scope = _scopeFactory.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        return await userRepository.StoreAsync(user);
    }

    private async Task DeleteUserStateAsync<T>(string identityId, IGrainState<T> grainState, UserState userState)
    {
        var eTag = long.TryParse(grainState.ETag, out var parsedETag) ? parsedETag : 0;
        using var scope = _scopeFactory.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var result = await userRepository.DeleteByIdentityIdAsync(userState.IdentityId, eTag);
        ApplyClearResult(identityId, grainState, result);
    }

    private void ApplyReadResult<T>(string identityId, IGrainState<T> grainState, FluentResults.Result<User?> result)
    {
        ThrowIfFailed(result, identityId, "read", _logger.LogReadStateError);

        if (result.Value is null)
        {
            SetMissingState(grainState);
            _logger.LogUserNotFoundForRead(identityId);
            return;
        }

        SetLoadedState(grainState, result.Value, result.Value.ETag);
        _logger.LogUserStateLoaded(identityId);
    }

    private void ApplyWriteResult<T>(string identityId, IGrainState<T> grainState, FluentResults.Result<User> result)
    {
        ThrowIfFailed(result, identityId, "write", _logger.LogWriteStateError);
        SetLoadedState(grainState, result.Value, result.Value.ETag);
        _logger.LogUserStateWritten(identityId);
    }

    private void ApplyClearResult<T>(string identityId, IGrainState<T> grainState, FluentResults.Result<bool> result)
    {
        ThrowIfFailed(result, identityId, "clear", _logger.LogClearStateError);

        if (!result.Value)
        {
            _logger.LogUserStateClearSkipped(identityId, grainState.ETag);
            return;
        }

        SetMissingState(grainState);
        _logger.LogUserStateCleared(identityId);
    }

    private static UserState RequireUserState<T>(IGrainState<T> grainState)
    {
        if (grainState.State is UserState userState)
        {
            return userState;
        }

        throw new InvalidOperationException($"Expected UserState but got {typeof(T).Name}");
    }

    private void SetLoadedState<T>(IGrainState<T> grainState, User user, long eTag)
    {
        grainState.State = _mapper.Map<T>(user);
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
        string identityId,
        string operation,
        Action<Exception?, string> logError)
    {
        if (result.IsSuccess)
        {
            return;
        }

        logError(null, identityId);
        throw new InvalidOperationException(
            $"Failed to {operation} state for user '{identityId}': {string.Join(", ", result.Errors.Select(GetErrorMessage))}");
    }

    private static string GetErrorMessage(IError error) => error.Message;
}
