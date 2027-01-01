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
        _state.State = new RecordState
        {
            EntitySchemaName = request.EntitySchemaName,
            ETag = FirstETag,
            CreatedAt = NowInMilliseconds(),
            Record = request.Record
        };
        return await SaveAsync();
    }

    // The activation is not kept: the next call asks the database again.
    private async Task<CreateRecordGrainResult> SaveAsync()
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (InconsistentStateException)
        {
            return CreateRecordGrainResult.AlreadyExists();
        }
        finally
        {
            DeactivateOnIdle();
        }

        return CreateRecordGrainResult.Success(_state.State.ETag, _state.State.CreatedAt, _state.State.Record);
    }

    // The database keeps milliseconds.
    private DateTimeOffset NowInMilliseconds()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
    }
}