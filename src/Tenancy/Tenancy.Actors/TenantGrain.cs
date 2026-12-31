using Dilcore.Authentication.Abstractions;
using Dilcore.Identity.Actors.Abstractions;
using Dilcore.Tenancy.Actors.Abstractions;
using Dilcore.Tenancy.Actors.Storage;
using Orleans.Storage;

namespace Dilcore.Tenancy.Actors;

/// <summary>
/// Orleans grain representing a tenant entity.
/// Grain key is the tenant name (lower kebab-case).
/// </summary>
public partial class TenantGrain : Grain, ITenantGrain, IRemindable
{
    private const string AssignRoleReminder = "assign-role-to-owner";
    private const int MaxStorageIdentifierAttempts = 5;
    private readonly IPersistentState<TenantState> _state;
    private readonly IGrainFactory _grainFactory;
    private readonly IUserContextResolver _userContext;
    private readonly ILogger<TenantGrain> _logger;
    private readonly TimeProvider _timeProvider;

    public TenantGrain(
        [PersistentState("tenant", "TenantStore")] IPersistentState<TenantState> state,
        IGrainFactory grainFactory,
        IUserContextResolver userContext,
        ILogger<TenantGrain> logger,
        TimeProvider timeProvider)
    {
        _state = state;
        _grainFactory = grainFactory;
        _userContext = userContext;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        _logger.LogTenantGrainActivating(this.GetPrimaryKeyString());
        return base.OnActivateAsync(cancellationToken);
    }

    public override Task OnDeactivateAsync(DeactivationReason reason, CancellationToken cancellationToken)
    {
        _logger.LogTenantGrainDeactivating(this.GetPrimaryKeyString(), reason.ToString());
        return base.OnDeactivateAsync(reason, cancellationToken);
    }

    public async Task<TenantCreationResult> CreateAsync(CreateTenantGrainCommand command)
    {
        var tenantName = this.GetPrimaryKeyString();

        if (_state.State.IsCreated)
        {
            _logger.LogTenantAlreadyExists(tenantName);
            return TenantCreationResult.Failure($"Tenant '{tenantName}' already exists.");
        }

        if (!await PersistCreationAsync(tenantName, command))
        {
            return TenantCreationResult.Failure(
                $"Failed to allocate a unique storage identifier for tenant '{tenantName}'.");
        }

        await AssignCreatorAccessAsync(tenantName);
        _logger.LogTenantCreated(tenantName, command.DisplayName);
        return TenantCreationResult.Success(ToDto());
    }

    private async Task<bool> PersistCreationAsync(string tenantName, CreateTenantGrainCommand command)
    {
        var attempt = 1;
        var saved = false;
        while (attempt <= MaxStorageIdentifierAttempts && !saved)
        {
            saved = await TryCreateAttemptAsync(tenantName, command, attempt);
            attempt++;
        }

        return saved || ResetAndFail();
    }

    private bool ResetAndFail()
    {
        ResetUnpersistedCreation();
        return false;
    }

    private async Task<bool> TryCreateAttemptAsync(string tenantName, CreateTenantGrainCommand command, int attempt)
    {
        ApplyCreation(tenantName, command);
        return await TryWriteCreationAsync(tenantName, attempt);
    }

    private async Task<bool> TryWriteCreationAsync(string tenantName, int attempt)
    {
        try
        {
            await _state.WriteStateAsync();
            return true;
        }
        catch (Exception ex) when (IsDuplicateStorageIdentifier(ex))
        {
            _logger.LogStorageIdentifierCollision(tenantName, _state.State.StorageIdentifier, attempt);
            return false;
        }
        catch
        {
            ResetUnpersistedCreation();
            throw;
        }
    }

    private static bool IsDuplicateStorageIdentifier(Exception exception) =>
        exception is DuplicateStorageIdentifierException ||
        exception.InnerException is DuplicateStorageIdentifierException;

    private void ResetUnpersistedCreation()
    {
        _state.State.IsCreated = false;
        DeactivateOnIdle();
    }

    private void ApplyCreation(string tenantName, CreateTenantGrainCommand command)
    {
        _state.State.SystemName = tenantName;
        _state.State.Name = command.DisplayName;
        _state.State.Description = command.Description;
        _state.State.IsCreated = true;
        _state.State.Id = Guid.CreateVersion7();
        _state.State.CreatedAt = _timeProvider.GetUtcNow().UtcDateTime;
        _state.State.StorageIdentifier = StorageIdentifierGenerator.Generate(command.DisplayName, _state.State.Id);
        _state.State.CreatedById = ResolveCreatedById(tenantName);
    }

    private string ResolveCreatedById(string tenantName)
    {
        if (_userContext.TryResolve(out var userContext) && userContext != null)
        {
            return userContext.Id;
        }

        _logger.LogTenantCreatedWithoutUser(tenantName);
        return UserConstants.SystemUserId;
    }

    private async Task AssignCreatorAccessAsync(string tenantName)
    {
        if (string.IsNullOrEmpty(_state.State.CreatedById))
        {
            _logger.LogTenantCreatedWithoutUser(tenantName);
            return;
        }

        await TryAssignOwnerRoleAsync(tenantName, _state.State.CreatedById);
    }

    public Task<TenantDto?> GetAsync()
    {
        if (!_state.State.IsCreated)
        {
            _logger.LogTenantNotFound(this.GetPrimaryKeyString());
            return Task.FromResult<TenantDto?>(null);
        }

        return Task.FromResult<TenantDto?>(ToDto());
    }

    public async Task<TenantUpdateResult> UpdateAsync(UpdateTenantGrainCommand command)
    {
        var tenantName = this.GetPrimaryKeyString();

        if (_state.State.IsCreated)
        {
            return await UpdateExistingAsync(tenantName, command);
        }

        _logger.LogTenantNotFound(tenantName);
        return new TenantUpdateResult { Status = TenantUpdateStatus.NotFound };
    }

    private async Task<TenantUpdateResult> UpdateExistingAsync(string tenantName, UpdateTenantGrainCommand command)
    {
        var isCurrent = command.ETag == _state.State.ETag;
        if (isCurrent)
        {
            _state.State.Name = command.DisplayName;
            _state.State.Description = command.Description;
            return await SaveUpdateAsync(tenantName);
        }

        return Outdated(tenantName);
    }

    private async Task<TenantUpdateResult> SaveUpdateAsync(string tenantName)
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (InconsistentStateException)
        {
            // Storage holds a newer tenant than this activation, so the next call reads it again.
            DeactivateOnIdle();
            return Outdated(tenantName);
        }

        _logger.LogTenantUpdated(tenantName);
        return new TenantUpdateResult { Status = TenantUpdateStatus.Updated, Tenant = ToDto() };
    }

    private TenantUpdateResult Outdated(string tenantName)
    {
        _logger.LogTenantUpdateOutdated(tenantName);
        return new TenantUpdateResult { Status = TenantUpdateStatus.Outdated };
    }

    public async Task ReceiveReminder(string reminderName, TickStatus status)
    {
        if (reminderName == AssignRoleReminder)
        {
            _logger.LogTenantReminderReceived(this.GetPrimaryKeyString(), _state.State.CreatedById);
            await TryAssignOwnerRoleAsync(this.GetPrimaryKeyString(), _state.State.CreatedById);
        }
    }

    private async Task TryAssignOwnerRoleAsync(string tenantName, string userId)
    {
        try
        {
            var userGrain = _grainFactory.GetGrain<IUserGrain>(userId);
            await userGrain.AssignTenantOwnerAsync(tenantName);

            _logger.LogTenantAddedToUser(tenantName, userId);
            await UnregisterAssignRoleReminderAsync(tenantName, userId);
        }
        catch (Exception ex)
        {
            await RegisterAssignRoleReminderAsync(tenantName, userId);
            _logger.LogTenantReminderError(ex, tenantName, userId);
        }
    }

    private async Task UnregisterAssignRoleReminderAsync(string tenantName, string userId)
    {
        var reminder = await this.GetReminder(AssignRoleReminder);
        if (reminder is null)
        {
            return;
        }

        await this.UnregisterReminder(reminder);
        _logger.LogTenantReminderUnregistered(tenantName, userId);
    }

    private async Task RegisterAssignRoleReminderAsync(string tenantName, string userId)
    {
        var existingReminder = await this.GetReminder(AssignRoleReminder);
        if (existingReminder is not null)
        {
            return;
        }

        await this.RegisterOrUpdateReminder(AssignRoleReminder, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
        _logger.LogTenantReminderRegistered(tenantName, userId);
    }

    private TenantDto ToDto() => new(
        _state.State.Id,
        _state.State.Name, // Name (display name)
        _state.State.SystemName,
        _state.State.Description,
        _state.State.StorageIdentifier,
        _state.State.IsCreated,
        _state.State.CreatedAt,
        _state.State.CreatedById,
        _state.State.ETag);
}