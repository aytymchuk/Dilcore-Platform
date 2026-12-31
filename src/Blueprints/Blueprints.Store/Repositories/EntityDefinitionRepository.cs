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

    public async Task<Result<EntityDefinition?>> GetBySchemaNameAsync(
        string schemaName, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<EntityDefinition?>();
        }

        var result = await _repository.GetAsync(SameSchemaName(schemaName), cancellationToken);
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

    public async Task<Result<IReadOnlyList<EntityDefinition>>> GetByExtendsEntityIdsAsync(
        IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<IReadOnlyList<EntityDefinition>>();
        }

        var baseIds = entityIds.Cast<Guid?>().ToList();
        var filter = Builders<EntityDefinitionDocument>.Filter.In(x => x.ExtendsEntityId, baseIds);
        var result = await _repository.GetListAsync(filter, cancellationToken);
        return MapList(result);
    }

    public async Task<Result<IReadOnlyList<string>>> GetTagsAsync(CancellationToken cancellationToken = default)
    {
        var indexes = await EnsureIndexesAsync(cancellationToken);
        if (indexes.IsFailed)
        {
            return indexes.ToResult<IReadOnlyList<string>>();
        }

        var result = await _repository.GetListAsync(
            Builders<EntityDefinitionDocument>.Filter.Empty, TagsOnly(), cancellationToken);
        return MapTags(result);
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
        var count = await _repository.CountAsync(filter, cancellationToken);
        if (count.IsFailed)
        {
            return count.ToResult<(IReadOnlyList<EntityDefinition>, long)>();
        }

        var items = await ReadInOrderAsync(filter, skip, take, cancellationToken);
        return WithTotal(items, count.Value);
    }

    private static Result<(IReadOnlyList<EntityDefinition> Items, long TotalCount)> WithTotal(
        Result<IReadOnlyList<EntityDefinition>> items, long totalCount)
    {
        if (items.IsFailed)
        {
            return items.ToResult<(IReadOnlyList<EntityDefinition>, long)>();
        }

        return Result.Ok((items.Value, totalCount));
    }

    private async Task<Result<IReadOnlyList<EntityDefinition>>> ReadInOrderAsync(
        FilterDefinition<EntityDefinitionDocument> filter,
        int skip,
        int take,
        CancellationToken cancellationToken) =>
        MapList(await _repository.GetListAsync(filter, PageInOrder(skip, take), cancellationToken));

    private static FindOptions<EntityDefinitionDocument, EntityDefinitionDocument> PageInOrder(int skip, int take)
    {
        var order = Builders<EntityDefinitionDocument>.Sort.Ascending(x => x.DisplayName).Ascending(x => x.Id);

        return new FindOptions<EntityDefinitionDocument, EntityDefinitionDocument>
        {
            Sort = order,
            Collation = MongoDbExtensions.IgnoringCase,
            Skip = skip,
            Limit = take
        };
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

    private static FindOptions<EntityDefinitionDocument, EntityDefinitionDocument> TagsOnly() =>
        new() { Projection = Builders<EntityDefinitionDocument>.Projection.Include(x => x.Metadata.Tags) };

    private static Result<IReadOnlyList<string>> MapTags<TDocuments>(Result<TDocuments> result)
        where TDocuments : IEnumerable<EntityDefinitionDocument>?
    {
        if (result.IsFailed)
        {
            return result.ToResult<IReadOnlyList<string>>();
        }

        IEnumerable<EntityDefinitionDocument> documents = result.Value ?? Enumerable.Empty<EntityDefinitionDocument>();
        return Result.Ok<IReadOnlyList<string>>(documents.SelectMany(TagsOf).ToList());
    }

    private static List<string> TagsOf(EntityDefinitionDocument document) => document.Metadata.Tags;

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

    // The unique index ignores case, so the check before a save must too.
    private static FilterDefinition<EntityDefinitionDocument> SameSchemaName(string schemaName) =>
        Builders<EntityDefinitionDocument>.Filter.Regex(x => x.SchemaName, WholeIgnoringCase(schemaName));

    private static BsonRegularExpression WholeIgnoringCase(string text) => new($"^{Regex.Escape(text)}$", "i");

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

    private static StringOrRegularExpression AsWholeTag(string tag) => WholeIgnoringCase(tag);

    private static void AddSearchFilter(List<FilterDefinition<EntityDefinitionDocument>> filters, string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return;
        }

        var anywhere = new BsonRegularExpression(Regex.Escape(searchTerm.Trim()), "i");
        var filter = Builders<EntityDefinitionDocument>.Filter;
        filters.Add(filter.Or(
            filter.Regex(x => x.DisplayName, anywhere),
            filter.Regex(x => x.Description, anywhere),
            filter.Regex(x => x.SchemaName, anywhere)));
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

        // Regular expressions, so that the count and the sorted read, which has a collation, match alike.
        var anyOfThem = tags.Select(AsWholeTag);
        filters.Add(Builders<EntityDefinitionDocument>.Filter.AnyStringIn(x => x.Metadata.Tags, anyOfThem));
    }
}