using Dilcore.Data.Actors.Abstractions;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

public class EntityDataGrain : Grain, IEntityDataGrain
{
    private const long FirstETag = 1;

    private readonly IPersistentState<RecordState> _state;
    private readonly TimeProvider _timeProvider;

    public EntityDataGrain(
        [PersistentState(DataGrainStores.RecordStateName, DataGrainStores.Records)] IPersistentState<RecordState> state,
        TimeProvider timeProvider)
    {
        _state = state;
        _timeProvider = timeProvider;
    }

    public async Task<CreateRecordGrainResult> CreateAsync(CreateRecordGrainRequest request)
    {
        var now = NowInMilliseconds();
        _state.State = new RecordState
        {
            EntitySchemaName = request.EntitySchemaName,
            ETag = FirstETag,
            CreatedAt = now,
            UpdatedAt = now,
            Record = request.Record
        };
        return await SaveAsync();
    }

    public async Task<RecordGrainResult?> GetAsync(string entitySchemaName)
    {
        if (IsHeld(entitySchemaName))
        {
            return ToResult();
        }

        return await LoadAsync(entitySchemaName);
    }

    // The key does not name the entity, so the held record is answered only for its own.
    private bool IsHeld(string entitySchemaName) =>
        _state.State.ETag >= FirstETag && _state.State.EntitySchemaName == entitySchemaName;

    // A missing record is not held: the next call asks the database again.
    private async Task<RecordGrainResult?> LoadAsync(string entitySchemaName)
    {
        _state.State = new RecordState { EntitySchemaName = entitySchemaName };
        await _state.ReadStateAsync();
        if (IsHeld(entitySchemaName))
        {
            return ToResult();
        }

        DeactivateOnIdle();
        return null;
    }

    private RecordGrainResult ToResult() =>
        new()
        {
            ETag = _state.State.ETag,
            CreatedAt = _state.State.CreatedAt,
            UpdatedAt = _state.State.UpdatedAt,
            Record = _state.State.Record
        };

    // After a refused or failed write the state is not what is stored, so the activation is dropped.
    private async Task<CreateRecordGrainResult> SaveAsync()
    {
        var isSaved = false;
        try
        {
            await _state.WriteStateAsync();
            isSaved = true;
        }
        catch (InconsistentStateException)
        {
            return CreateRecordGrainResult.AlreadyExists();
        }
        finally
        {
            KeepOnlyIf(isSaved);
        }

        return CreateRecordGrainResult.Success(_state.State.ETag, _state.State.CreatedAt, _state.State.Record);
    }

    private void KeepOnlyIf(bool isSaved)
    {
        if (isSaved)
        {
            return;
        }

        DeactivateOnIdle();
    }

    // The database keeps milliseconds.
    private DateTimeOffset NowInMilliseconds()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
    }
}