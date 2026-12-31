using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.Results.Abstractions;
using Dilcore.Tenancy.Core.Abstractions;
using Dilcore.Tenancy.Domain;
using FluentResults;
using Microsoft.Extensions.Logging;

namespace Dilcore.Tenancy.Store.Repositories;

public sealed class TenantRepository : ITenantRepository
{
    private readonly IGenericRepository<TenantDocument> _repository;
    private readonly ILogger<TenantRepository> _logger;

    public TenantRepository(
        IGenericRepository<TenantDocument> repository,
        ILogger<TenantRepository> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Tenant>> StoreAsync(Tenant tenant, CancellationToken cancellationToken = default)
    {
        var document = TenantDocument.FromDomain(tenant);
        var result = await _repository.StoreAsync(document, cancellationToken);
        return MapStoreResult(result);
    }

    private static Result<Tenant> MapStoreResult(Result<TenantDocument> result)
    {
        if (result.HasError<ConcurrencyConflictError>())
        {
            return Result.Fail<Tenant>(new ConflictError("The tenant was changed by another write."));
        }

        if (IsDuplicateStorageIdentifier(result))
        {
            return Result.Fail<Tenant>(new DuplicateStorageIdentifierError());
        }

        return result.IsFailed ? result.ToResult<Tenant>() : Result.Ok(result.Value.ToDomain());
    }

    public async Task<Result<Tenant?>> GetBySystemNameAsync(string systemName, CancellationToken cancellationToken = default)
    {
        var filter = Builders<TenantDocument>.Filter.Eq(x => x.SystemName, systemName);
        var result = await _repository.GetAsync(filter, cancellationToken);

        return MapOptional(result);
    }

    public async Task<Result<IReadOnlyList<Tenant>>> GetBySystemNamesAsync(IEnumerable<string> systemNames, CancellationToken cancellationToken = default)
    {
        var systemNamesList = systemNames.ToList();

        if (systemNamesList.Count == 0)
        {
            return Result.Ok<IReadOnlyList<Tenant>>([]);
        }

        var filter = Builders<TenantDocument>.Filter.In(x => x.SystemName, systemNamesList);
        var result = await _repository.GetListAsync(filter, cancellationToken);

        if (result.IsFailed)
        {
            return result.ToResult<IReadOnlyList<Tenant>>();
        }

        return Result.Ok<IReadOnlyList<Tenant>>((result.Value ?? []).Select(MapTenant).ToList());
    }

    private static Result<Tenant?> MapOptional(Result<TenantDocument> result)
    {
        if (result.IsSuccess)
        {
            return MapSuccessfulOptional(result.Value);
        }

        if (result.HasError<DocumentNotFoundError>())
        {
            return Result.Ok<Tenant?>(null);
        }

        return result.ToResult<Tenant?>();
    }

    private static Result<Tenant?> MapSuccessfulOptional(TenantDocument? document)
    {
        if (document is null)
        {
            return Result.Ok<Tenant?>(null);
        }

        return Result.Ok<Tenant?>(document.ToDomain());
    }

    private static Tenant MapTenant(TenantDocument document) => document.ToDomain();

    private static bool IsDuplicateStorageIdentifier(ResultBase result)
    {
        return result.Errors.OfType<DuplicateKeyError>().Any(MatchesStorageIdentifierIndex);
    }

    private static bool MatchesStorageIdentifierIndex(DuplicateKeyError error)
    {
        if (ContainsStorageIdentifierIndexName(error.Message))
        {
            return true;
        }

        return error.Reasons.Any(HasStorageIdentifierIndexName);
    }

    private static bool HasStorageIdentifierIndexName(IError reason) =>
        ContainsStorageIdentifierIndexName(reason.Message);

    private static bool ContainsStorageIdentifierIndexName(string? message) =>
        message is not null &&
        message.Contains(MongoDbExtensions.StorageIdentifierIndexName, StringComparison.OrdinalIgnoreCase);
}