using System.Text.RegularExpressions;
using AutoMapper;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Domain.Entities;
using Dilcore.Blueprints.Store.Entities;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;
using FluentResults;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Blueprints.Store.Repositories;

public sealed class EntityDefinitionRepository : IEntityDefinitionRepository
{
    private readonly IGenericRepository<EntityDefinitionDocument> _repository;
    private readonly IMapper _mapper;
    private readonly ITenantContextResolver _tenantContextResolver;
    private readonly IMongoDbCollectionFactory _collectionFactory;
    private readonly BlueprintsIndexInitializer _indexInitializer;

    public EntityDefinitionRepository(
        IGenericRepository<EntityDefinitionDocument> repository,
        IMapper mapper,
        ITenantContextResolver tenantContextResolver,
        IMongoDbCollectionFactory collectionFactory,
        BlueprintsIndexInitializer indexInitializer)
    {
        _repository = repository;
        _mapper = mapper;
        _tenantContextResolver = tenantContextResolver;
        _collectionFactory = collectionFactory;
        _indexInitializer = indexInitializer;
    }

    public async Task<Result<EntityDefinition>> StoreAsync(
        EntityDefinition entity, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<EntityDefinition>();
        }

        var document = _mapper.Map<EntityDefinitionDocument>(entity);
        var result = await _repository.StoreAsync(document, cancellationToken);
        return MapStoreResult(result, entity.SchemaName);
    }

    public async Task<Result<EntityDefinition?>> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<EntityDefinition?>();
        }

        var filter = Builders<EntityDefinitionDocument>.Filter.Eq(x => x.Id, id);
        var result = await _repository.GetAsync(filter, cancellationToken);
        return MapOptional(result);
    }

    public async Task<Result<IReadOnlyList<EntityDefinition>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        var result = await _repository.GetListAsync(Builders<EntityDefinitionDocument>.Filter.Empty, cancellationToken);
        return MapList(result);
    }

    public async Task<Result<IReadOnlyList<EntityDefinition>>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        var filter = Builders<EntityDefinitionDocument>.Filter.In(x => x.Id, ids);
        var result = await _repository.GetListAsync(filter, cancellationToken);
        return MapList(result);
    }

    public async Task<Result<IReadOnlyList<EntityDefinition>>> GetByExtendsEntityIdAsync(
        Guid entityId, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        var filter = Builders<EntityDefinitionDocument>.Filter.Eq(x => x.ExtendsEntityId, entityId);
        var result = await _repository.GetListAsync(filter, cancellationToken);
        return MapList(result);
    }

    public async Task<Result> DeleteAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes;
        }

        var filter = Builders<EntityDefinitionDocument>.Filter.Eq(x => x.Id, id);
        var result = await _repository.DeleteAsync(filter, cancellationToken);
        return result.ToResult();
    }

    public async Task<Result<bool>> ExistsBySchemaNameAsync(
        string schemaName, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<bool>();
        }

        return await _repository.HasAnyAsync(SameSchemaName(schemaName), cancellationToken);
    }

    public async Task<Result<(IReadOnlyList<EntityDefinition> Items, long TotalCount)>> GetPagedAsync(
        int skip,
        int take,
        string? searchTerm = null,
        bool? isAbstract = null,
        IReadOnlyList<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePaging(skip, take);

        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<(IReadOnlyList<EntityDefinition>, long)>();
        }

        return await QueryPageAsync(skip, take, searchTerm, isAbstract, tags, cancellationToken);
    }

    private async Task<Result<(IReadOnlyList<EntityDefinition> Items, long TotalCount)>> QueryPageAsync(
        int skip,
        int take,
        string? searchTerm,
        bool? isAbstract,
        IReadOnlyList<string>? tags,
        CancellationToken cancellationToken)
    {
        var filter = BuildFilter(searchTerm, isAbstract, tags);
        var countResult = await _repository.CountAsync(filter, cancellationToken);
        if (countResult.IsFailed)
        {
            return countResult.ToResult<(IReadOnlyList<EntityDefinition>, long)>();
        }

        var items = await CollectPageAsync(filter, skip, take, cancellationToken);
        return Result.Ok<(IReadOnlyList<EntityDefinition>, long)>((items, countResult.Value));
    }

    private static void ValidatePaging(int skip, int take)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfLessThan(take, 1);
    }

    private async Task<Result> EnsureIndexesAsync(CancellationToken cancellationToken)
    {
        if (!_tenantContextResolver.TryResolve(out var tenantContext) || tenantContext is null)
        {
            return Result.Ok();
        }

        if (string.IsNullOrWhiteSpace(tenantContext.StorageIdentifier))
        {
            return Result.Ok();
        }

        return await _indexInitializer.EnsureAsync(
            tenantContext.StorageIdentifier,
            _collectionFactory,
            cancellationToken);
    }

    private Result<IReadOnlyList<EntityDefinition>> MapList<TDocuments>(Result<TDocuments> result)
        where TDocuments : IEnumerable<EntityDefinitionDocument>?
    {
        if (result.IsFailed)
        {
            return result.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        IEnumerable<EntityDefinitionDocument> documents = result.Value ?? Enumerable.Empty<EntityDefinitionDocument>();
        return Result.Ok<IReadOnlyList<EntityDefinition>>(
            documents.Select(_mapper.Map<EntityDefinition>).ToList());
    }

    private Result<EntityDefinition> MapStoreResult(Result<EntityDefinitionDocument> result, string schemaName)
    {
        if (result.HasError<DuplicateKeyError>())
        {
            return Result.Fail<EntityDefinition>(
                new ConflictError($"An entity definition with schema name '{schemaName}' already exists."));
        }

        if (result.IsFailed)
        {
            return result.ToResult<EntityDefinition>();
        }

        return Result.Ok(_mapper.Map<EntityDefinition>(result.Value));
    }

    private Result<EntityDefinition?> MapOptional(Result<EntityDefinitionDocument> result)
    {
        if (result.IsSuccess)
        {
            return MapFound(result.Value);
        }

        if (result.HasError<DocumentNotFoundError>())
        {
            return Result.Ok<EntityDefinition?>(null);
        }

        return result.ToResult<EntityDefinition?>();
    }

    private Result<EntityDefinition?> MapFound(EntityDefinitionDocument? document)
    {
        if (document is null)
        {
            return Result.Ok<EntityDefinition?>(null);
        }

        return Result.Ok<EntityDefinition?>(_mapper.Map<EntityDefinition>(document));
    }

    private async Task<List<EntityDefinition>> CollectPageAsync(
        FilterDefinition<EntityDefinitionDocument> filter,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var items = new List<EntityDefinition>();
        var skipped = 0;
        await foreach (var doc in _repository.GetAsyncEnumerable(filter).WithCancellation(cancellationToken))
        {
            CollectUntilFull(doc, skip, take, ref skipped, items);
        }

        return items;
    }

    private void CollectUntilFull(
        EntityDefinitionDocument doc,
        int skip,
        int take,
        ref int skipped,
        List<EntityDefinition> items)
    {
        if (items.Count >= take)
        {
            return;
        }

        CollectPageItem(doc, skip, ref skipped, items);
    }

    private void CollectPageItem(
        EntityDefinitionDocument doc,
        int skip,
        ref int skipped,
        List<EntityDefinition> items)
    {
        if (skipped < skip)
        {
            skipped++;
            return;
        }

        items.Add(_mapper.Map<EntityDefinition>(doc));
    }

    // The unique index ignores case, so the check before a save must too.
    private static FilterDefinition<EntityDefinitionDocument> SameSchemaName(string schemaName)
    {
        var whole = new BsonRegularExpression($"^{Regex.Escape(schemaName)}$", "i");

        return Builders<EntityDefinitionDocument>.Filter.Regex(x => x.SchemaName, whole);
    }

    private static FilterDefinition<EntityDefinitionDocument> BuildFilter(
        string? searchTerm, bool? isAbstract, IReadOnlyList<string>? tags)
    {
        var filters = new List<FilterDefinition<EntityDefinitionDocument>>();
        AddSearchFilter(filters, searchTerm);
        AddAbstractFilter(filters, isAbstract);
        AddTagsFilter(filters, tags);

        if (filters.Count == 0)
        {
            return Builders<EntityDefinitionDocument>.Filter.Empty;
        }

        return Builders<EntityDefinitionDocument>.Filter.And(filters);
    }

    private static void AddSearchFilter(List<FilterDefinition<EntityDefinitionDocument>> filters, string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return;
        }

        filters.Add(Builders<EntityDefinitionDocument>.Filter.Regex(
            x => x.DisplayName,
            new BsonRegularExpression(Regex.Escape(searchTerm), "i")));
    }

    private static void AddAbstractFilter(List<FilterDefinition<EntityDefinitionDocument>> filters, bool? isAbstract)
    {
        if (!isAbstract.HasValue)
        {
            return;
        }

        filters.Add(Builders<EntityDefinitionDocument>.Filter.Eq(x => x.IsAbstract, isAbstract.Value));
    }

    private static void AddTagsFilter(List<FilterDefinition<EntityDefinitionDocument>> filters, IReadOnlyList<string>? tags)
    {
        if (tags is not { Count: > 0 })
        {
            return;
        }

        filters.Add(Builders<EntityDefinitionDocument>.Filter.AnyIn(x => x.Metadata.Tags, tags));
    }
}