using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Concurrency;

namespace Dilcore.Data.Actors;

[StatelessWorker]
public class EntityRecordsGrain : Grain, IEntityRecordsGrain
{
    private readonly IServiceScopeFactory _scopeFactory;

    public EntityRecordsGrain(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<bool> HasRecordsAsync(string entitySchemaName)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRecordRepository>();
        var found = await repository.HasAnyAsync(entitySchemaName);
        if (found.IsSuccess)
        {
            return found.Value;
        }

        throw new InvalidOperationException("Failed to look for records.");
    }
}