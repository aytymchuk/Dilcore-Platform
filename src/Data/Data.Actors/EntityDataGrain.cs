using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MultiTenant.Abstractions;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

public class EntityDataGrain : Grain, IEntityDataGrain
{
    private const long FirstETag = 1;

    private readonly IPersistentState<RecordState> _state;
    private readonly ITenantContextResolver _tenantContextResolver;
    private readonly TimeProvider _timeProvider;

    public EntityDataGrain(
        [PersistentState(DataGrainStores.RecordStateName, DataGrainStores.Records)] IPersistentState<RecordState> state,
        ITenantContextResolver tenantContextResolver,
        TimeProvider timeProvider)
    {
        _state = state;
        _tenantContextResolver = tenantContextResolver;
        _timeProvider = timeProvider;
    }

    public async Task<CreateRecordGrainResult> CreateAsync(CreateRecordGrainRequest request)
    {
        var key = RecordGrainKey.Parse(this.GetPrimaryKeyString());
        EnsureCurrentTenant(key.TenantId);
        if (_state.RecordExists)
        {
            return CreateRecordGrainResult.AlreadyExists();
        }

        Stage(key.RecordId, request);
        return await SaveAsync();
    }

    // An activation made for another tenant has not read its record, so it is dropped.
    private void EnsureCurrentTenant(Guid tenantId)
    {
        if (TenantGuard.IsCurrentTenant(_tenantContextResolver, tenantId))
        {
            return;
        }

        DeactivateOnIdle();
        TenantGuard.EnsureCurrentTenant(_tenantContextResolver, tenantId);
    }

    private void Stage(Guid recordId, CreateRecordGrainRequest request)
    {
        var now = NowInMilliseconds();
        _state.State.Record = new StoredRecord(recordId, FirstETag, now, now, request.DataJson);
        _state.State.Fields = request.Fields;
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

        return ToSuccess(_state.State.Record!);
    }

    // The database keeps milliseconds.
    private DateTimeOffset NowInMilliseconds()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
    }

    private static CreateRecordGrainResult ToSuccess(StoredRecord record) =>
        CreateRecordGrainResult.Success(record.Id, record.ETag, record.CreatedAt, record.UpdatedAt, record.DataJson);
}