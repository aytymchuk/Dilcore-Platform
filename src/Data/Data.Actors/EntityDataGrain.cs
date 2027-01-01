using Dilcore.Data.Actors.Abstractions;
using Newtonsoft.Json.Linq;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

public class EntityDataGrain : Grain, IEntityDataGrain
{
    private readonly IPersistentState<RecordState> _state;
    private readonly TimeProvider _timeProvider;
    private LinkRefusal? _refusal;

    public EntityDataGrain(
        [PersistentState(DataGrainStores.RecordStateName, DataGrainStores.Records)] IPersistentState<RecordState> state,
        TimeProvider timeProvider)
    {
        _state = state;
        _timeProvider = timeProvider;
    }

    public async Task<CreateRecordGrainResult> CreateAsync(CreateRecordGrainRequest request)
    {
        _state.State = NewState(request, NowInMilliseconds());
        if (await SaveAsync())
        {
            return await CreatedAsync();
        }

        return _refusal is { } refusal
            ? CreateRecordGrainResult.Refused(refusal)
            : CreateRecordGrainResult.AlreadyExists();
    }

    public Task ReloadAsync()
    {
        DeactivateOnIdle();
        return Task.CompletedTask;
    }

    public async Task<UpdateRecordGrainResult> UpdateAsync(UpdateRecordGrainRequest request)
    {
        if (await GetAsync(request.EntitySchemaName) is null)
        {
            return UpdateRecordGrainResult.NotFound();
        }

        if (_state.State.ETag == request.ETag)
        {
            return await ApplyAsync(request);
        }

        return UpdateRecordGrainResult.Outdated();
    }

    public async Task<DeleteRecordGrainResult> DeleteAsync(string entitySchemaName, long eTag)
    {
        if (await GetAsync(entitySchemaName) is null)
        {
            return DeleteRecordGrainResult.NotFound();
        }

        if (_state.State.ETag == eTag)
        {
            return await RemoveAsync();
        }

        return DeleteRecordGrainResult.Outdated();
    }

    public async Task<RecordGrainResult?> GetAsync(string entitySchemaName)
    {
        if (IsHeld(entitySchemaName))
        {
            return ToResult();
        }

        return await LoadAsync(entitySchemaName);
    }

    private static RecordState NewState(CreateRecordGrainRequest request, DateTimeOffset now) =>
        new()
        {
            EntitySchemaName = request.EntitySchemaName,
            ETag = ETagAt(now),
            CreatedAt = now,
            UpdatedAt = now,
            Record = request.Record,
            Links = LinkMapping.ToInbound(request.Links)
        };

    // The key does not name the entity, so the held record is answered only for its own.
    private bool IsHeld(string entitySchemaName) =>
        _state.State.ETag > RecordState.NoETag && _state.State.EntitySchemaName == entitySchemaName;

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

    private async Task<CreateRecordGrainResult> CreatedAsync()
    {
        var changed = _state.State.ChangedRecords;
        await ReadIfChangedAsync(changed);
        var created = CreateRecordGrainResult.Success(
            _state.State.ETag, _state.State.CreatedAt, _state.State.Record);

        return created with { ChangedRecords = [.. changed] };
    }

    // A record that links to itself was written a second time, after the values held here.
    private async Task ReadIfChangedAsync(IReadOnlyList<Guid> changed)
    {
        if (changed.Contains(this.GetPrimaryKey(out _)))
        {
            await RereadAsync();
        }
    }

    // What is held is out of date after the second write, so it is dropped if it cannot be read again.
    private async Task RereadAsync()
    {
        try
        {
            await _state.ReadStateAsync();
        }
        catch
        {
            DeactivateOnIdle();
            throw;
        }
    }

    private async Task<UpdateRecordGrainResult> ApplyAsync(UpdateRecordGrainRequest request)
    {
        _state.State.Record = Merge(_state.State.Record, request.Changes);
        _state.State.Links = LinkMapping.ToInbound(request.Links);
        var now = NowInMilliseconds();
        _state.State.ETag = Math.Max(ETagAt(now), _state.State.ETag + 1);
        _state.State.UpdatedAt = now;

        if (await SaveAsync())
        {
            return await UpdatedAsync();
        }

        return _refusal is { } refusal
            ? UpdateRecordGrainResult.Refused(refusal)
            : UpdateRecordGrainResult.Outdated();
    }

    private async Task<UpdateRecordGrainResult> UpdatedAsync()
    {
        var changed = _state.State.ChangedRecords;
        await ReadIfChangedAsync(changed);

        return UpdateRecordGrainResult.Success(ToResult()) with { ChangedRecords = [.. changed] };
    }

    // The activation is dropped whatever happens: after a delete there is nothing to hold.
    private async Task<DeleteRecordGrainResult> RemoveAsync()
    {
        try
        {
            await _state.ClearStateAsync();
        }
        catch (InconsistentStateException)
        {
            return DeleteRecordGrainResult.Outdated();
        }
        finally
        {
            DeactivateOnIdle();
        }

        return DeleteRecordGrainResult.Success();
    }

    // Objects are merged at any depth, arrays and nulls replace. The held record is not changed in place,
    // because an earlier answer may still point to it.
    private static JObject Merge(JObject record, JObject changes)
    {
        var merged = (JObject)record.DeepClone();
        merged.Merge(changes, new JsonMergeSettings
        {
            MergeArrayHandling = MergeArrayHandling.Replace,
            MergeNullValueHandling = MergeNullValueHandling.Merge
        });

        return merged;
    }

    // After a refused or failed write the state is not what is stored, so the activation is dropped.
    private async Task<bool> SaveAsync()
    {
        var isSaved = false;
        try
        {
            isSaved = await TryWriteAsync();
        }
        finally
        {
            _state.State.Links = [];
            KeepOnlyIf(isSaved);
        }

        return isSaved;
    }

    private async Task<bool> TryWriteAsync()
    {
        _refusal = null;
        try
        {
            await _state.WriteStateAsync();
            return true;
        }
        catch (LinkRefusedException refused)
        {
            _refusal = refused.Refusal;
            return false;
        }
        catch (InconsistentStateException)
        {
            return false;
        }
    }

    private void KeepOnlyIf(bool isSaved)
    {
        if (isSaved)
        {
            return;
        }

        DeactivateOnIdle();
    }

    // The time of the write, so that a record made again under a deleted record's id does not get its eTag.
    private static long ETagAt(DateTimeOffset now) => now.ToUnixTimeMilliseconds();

    // The database keeps milliseconds.
    private DateTimeOffset NowInMilliseconds()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
    }
}