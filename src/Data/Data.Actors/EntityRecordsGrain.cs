using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Actors.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MultiTenant.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Concurrency;

namespace Dilcore.Data.Actors;

[StatelessWorker]
public class EntityRecordsGrain : Grain, IEntityRecordsGrain
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITenantContextResolver _tenantContextResolver;

    public EntityRecordsGrain(IServiceScopeFactory scopeFactory, ITenantContextResolver tenantContextResolver)
    {
        _scopeFactory = scopeFactory;
        _tenantContextResolver = tenantContextResolver;
    }

    public async Task<bool> HasRecordsAsync(string entitySchemaName)
    {
        var tenantId = TenantGrainKey.ParseTenantId(this.GetPrimaryKeyString());
        _tenantContextResolver.EnsureCurrentTenant(tenantId);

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