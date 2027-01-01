using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Orleans.Concurrency;

namespace Dilcore.Data.Actors;

[StatelessWorker]
public class EntityRecordsGrain : Grain, IEntityRecordsGrain
{
    private readonly IRecordRepository _repository;

    public EntityRecordsGrain(IRecordRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> HasRecordsAsync(string entitySchemaName)
    {
        var found = await _repository.HasAnyAsync(entitySchemaName);
        if (found.IsSuccess)
        {
            return found.Value;
        }

        throw new InvalidOperationException("Failed to look for records.");
    }
}