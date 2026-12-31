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
        if (_state.RecordExists)
        {
            return CreateRecordGrainResult.AlreadyExists();
        }

        _state.State = new RecordState
        {
            ETag = FirstETag,
            CreatedAt = NowInMilliseconds(),
            DataJson = request.DataJson
        };
        return await SaveAsync();
    }

    // A failed write leaves state that was never stored, so the next call reads it again.
    private async Task<CreateRecordGrainResult> SaveAsync()
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (InconsistentStateException)
        {
            DeactivateOnIdle();
            return CreateRecordGrainResult.AlreadyExists();
        }
        catch
        {
            DeactivateOnIdle();
            throw;
        }

        return CreateRecordGrainResult.Success(_state.State.ETag, _state.State.CreatedAt);
    }

    // The database keeps milliseconds.
    private DateTimeOffset NowInMilliseconds()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
    }
}