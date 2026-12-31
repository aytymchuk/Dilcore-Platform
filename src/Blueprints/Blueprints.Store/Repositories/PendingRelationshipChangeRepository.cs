using Dilcore.Blueprints.Store.Entities;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using FluentResults;
using MongoDB.Driver;

namespace Dilcore.Blueprints.Store.Repositories;

public sealed class PendingRelationshipChangeRepository : IPendingRelationshipChangeRepository
{
    private readonly IGenericRepository<PendingRelationshipChangeDocument> _repository;

    public PendingRelationshipChangeRepository(IGenericRepository<PendingRelationshipChangeDocument> repository)
    {
        _repository = repository;
    }

    public async Task<Result<PendingRelationshipChangeDocument?>> GetByTenantIdAsync(
        Guid tenantId, CancellationToken cancellationToken = default)
    {
        var filter = Builders<PendingRelationshipChangeDocument>.Filter.Eq(x => x.Id, tenantId);
        var result = await _repository.GetAsync(filter, cancellationToken);
        return MapOptional(result);
    }

    public Task<Result<PendingRelationshipChangeDocument>> StoreAsync(
        PendingRelationshipChangeDocument document, CancellationToken cancellationToken = default)
    {
        return _repository.StoreAsync(document, cancellationToken);
    }

    public async Task<Result> DeleteAsync(
        Guid tenantId, CancellationToken cancellationToken = default)
    {
        var filter = Builders<PendingRelationshipChangeDocument>.Filter.Eq(x => x.Id, tenantId);
        var result = await _repository.DeleteAsync(filter, cancellationToken);
        if (result.IsSuccess || result.HasError<DocumentNotFoundError>())
        {
            return Result.Ok();
        }

        return result.ToResult();
    }

    private static Result<PendingRelationshipChangeDocument?> MapOptional(
        Result<PendingRelationshipChangeDocument> result)
    {
        if (result.IsSuccess)
        {
            return Result.Ok<PendingRelationshipChangeDocument?>(result.Value);
        }

        if (result.HasError<DocumentNotFoundError>())
        {
            return Result.Ok<PendingRelationshipChangeDocument?>(null);
        }

        return result.ToResult<PendingRelationshipChangeDocument?>();
    }
}