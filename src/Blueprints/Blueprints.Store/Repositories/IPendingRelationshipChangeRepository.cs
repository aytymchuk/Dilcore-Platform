using Dilcore.Blueprints.Store.Entities;
using FluentResults;

namespace Dilcore.Blueprints.Store.Repositories;

/// <summary>
/// Persists in-flight cross-entity relationship change sagas keyed by tenant id in the platform-level
/// BlueprintsSystem database so Orleans reminder recovery can resume without tenant request context.
/// </summary>
public interface IPendingRelationshipChangeRepository
{
    Task<Result<PendingRelationshipChangeDocument?>> GetByTenantIdAsync(
        Guid tenantId, CancellationToken cancellationToken = default);

    Task<Result<PendingRelationshipChangeDocument>> StoreAsync(
        PendingRelationshipChangeDocument document, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(
        Guid tenantId, CancellationToken cancellationToken = default);
}