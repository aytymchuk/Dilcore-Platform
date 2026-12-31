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
    private readonly ConcurrentQueue<string> _queuedErrors = new();
    private long _lastETag;
    private int _remainingStorageIdentifierCollisions;

    public void ResetFaults()
    {
        _remainingStorageIdentifierCollisions = 0;
        while (_queuedErrors.TryDequeue(out _))
        {
        }
    }

    public void FailNextWritesWithDuplicateStorageIdentifier(int count)
    {
        _remainingStorageIdentifierCollisions = count;
    }

    public void FailNextWriteWithDuplicateSystemName()
    {
        _queuedErrors.Enqueue("E11000 duplicate key error index: Tenancy.tenants.$tenants_system_name");
    }

    public void SeedLegacyTenant(Tenant tenant)
    {
        Save(tenant);
    }

    public Task<Result<Tenant>> StoreAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        if (TryDequeueCollision(out var collision))
        {
            return Task.FromResult(collision);
        }

        var storedETag = _tenants.TryGetValue(tenant.SystemName, out var stored) ? stored.ETag : 0;
        if (tenant.ETag == storedETag)
        {
            return Task.FromResult(Result.Ok(Save(tenant)));
        }

        return Task.FromResult(Result.Fail<Tenant>(new ConflictError("Outdated.")));
    }

    private bool TryDequeueCollision(out Result<Tenant> failure)
    {
        if (_remainingStorageIdentifierCollisions > 0)
        {
            _remainingStorageIdentifierCollisions--;
            failure = Result.Fail<Tenant>(new DuplicateStorageIdentifierError());
            return true;
        }

        if (_queuedErrors.TryDequeue(out var message))
        {
            failure = Result.Fail<Tenant>(new Error(message));
            return true;
        }

        failure = default!;
        return false;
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