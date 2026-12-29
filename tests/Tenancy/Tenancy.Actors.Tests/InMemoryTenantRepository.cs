using System.Collections.Concurrent;
using Dilcore.Results.Abstractions;
using Dilcore.Tenancy.Core.Abstractions;
using Dilcore.Tenancy.Domain;
using FluentResults;

namespace Dilcore.Tenancy.Actors.Tests;

/// <summary>Keeps tenants as MongoDB does: every write gets a new ETag, and an outdated one is refused.</summary>
public class InMemoryTenantRepository : ITenantRepository
{
    private readonly ConcurrentDictionary<string, Tenant> _tenants = new();
    private long _lastETag;

    public Task<Result<Tenant>> StoreAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        var storedETag = _tenants.TryGetValue(tenant.SystemName, out var stored) ? stored.ETag : 0;
        if (tenant.ETag == storedETag)
        {
            return Task.FromResult(Result.Ok(Save(tenant)));
        }

        return Task.FromResult(Result.Fail<Tenant>(new ConflictError("Outdated.")));
    }

    public Task<Result<Tenant?>> GetBySystemNameAsync(string systemName, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Ok(_tenants.GetValueOrDefault(systemName)));

    public Task<Result<IReadOnlyList<Tenant>>> GetBySystemNamesAsync(
        IEnumerable<string> systemNames,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    // A write that the grain does not know about.
    public void ChangeBehindTheGrain(string systemName, string name) =>
        Save(_tenants[systemName] with { Name = name });

    private Tenant Save(Tenant tenant)
    {
        var saved = tenant with { ETag = Interlocked.Increment(ref _lastETag) };
        _tenants[tenant.SystemName] = saved;

        return saved;
    }
}