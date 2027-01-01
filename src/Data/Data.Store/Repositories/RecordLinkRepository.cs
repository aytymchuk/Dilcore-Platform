using Dilcore.Data.Core.Abstractions;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Json;
using Dilcore.MongoDB.Abstractions.Keys;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store.Repositories;

public class RecordLinkRepository : BsonDocumentRepository, IRecordLinkRepository
{
    private const string FailureMessage = "Record storage operation failed.";

    private readonly IBsonJsonConverter _converter;
    private readonly LinkIndexRegistry _indexes;
    private readonly ILogger<RecordLinkRepository> _logger;

    public RecordLinkRepository(
        IMongoDbCollectionFactory collectionFactory,
        IBsonJsonConverter converter,
        LinkIndexRegistry indexes,
        ILogger<RecordLinkRepository> logger)
        : base(new MongoDatabaseKey(MongoDbExtensions.DatabaseName), collectionFactory)
    {
        _converter = converter;
        _indexes = indexes;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<Guid>>> WriteAsync(
        WriteRecordRequest request,
        long? replacedETag,
        IReadOnlyList<InboundLinks> links,
        CancellationToken cancellationToken = default)
    {
        var document = RecordDocumentBuilder.Build(request, _converter);
        if (document.IsFailed)
        {
            return Sanitize<IReadOnlyList<Guid>>(Result.Fail(FailureMessage), "write-linked");
        }

        var collectionName = DataStorageNames.CollectionName(request.EntitySchemaName);
        var result = await ExecuteAsync(collectionName, RunAsync, cancellationToken);
        return Sanitize(result, "write-linked");

        Task<Result<IReadOnlyList<Guid>>> RunAsync(IMongoCollection<BsonDocument> records) =>
            InTransactionAsync(records, request, document.Value, replacedETag, links, cancellationToken);
    }

    private static Task<Result<IReadOnlyList<Guid>>> InTransactionAsync(
        IMongoCollection<BsonDocument> records,
        WriteRecordRequest request,
        BsonDocument document,
        long? replacedETag,
        IReadOnlyList<InboundLinks> links,
        CancellationToken cancellationToken)
    {
        return LinkTransaction.RunAsync(records.Database.Client, ApplyAsync, cancellationToken);

        Task<IReadOnlyList<Guid>> ApplyAsync(IClientSessionHandle session, CancellationToken ct) =>
            new LinkedWrite(records, session, request).RunAsync(document, replacedETag, links, ct);
    }

    public async Task<Result<IReadOnlyList<Guid>>> FindExistingAsync(
        string entitySchemaName, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var result = await ExecuteAsync(collectionName, FindAsync, cancellationToken);
        return Sanitize(result, "find-existing");

        async Task<Result<IReadOnlyList<Guid>>> FindAsync(IMongoCollection<BsonDocument> records)
        {
            var filter = Builders<BsonDocument>.Filter.In(RecordDocumentFields.Id, ids.Select(RecordFilters.Uuid));
            var onlyIds = Builders<BsonDocument>.Projection.Include(RecordDocumentFields.Id);
            var found = await records.Find(filter).Project(onlyIds).ToListAsync(cancellationToken);
            return Result.Ok<IReadOnlyList<Guid>>(found.Select(IdOf).ToList());
        }
    }

    public async Task<Result<IReadOnlyList<LinkHolder>>> FindLinkingAsync(
        string entitySchemaName,
        string linkName,
        IReadOnlyList<Guid> targetIds,
        CancellationToken cancellationToken = default)
    {
        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        return Sanitize(await ExecuteAsync(collectionName, FindAsync, cancellationToken), "find-linking");

        async Task<Result<IReadOnlyList<LinkHolder>>> FindAsync(IMongoCollection<BsonDocument> records)
        {
            var sort = Builders<BsonDocument>.Sort.Ascending(RecordDocumentFields.Id);
            var linking = records.Find(RecordFilters.LinkingTo(linkName, targetIds));
            var found = await linking.Sort(sort).Project(Only(linkName)).ToListAsync(cancellationToken);
            return Result.Ok<IReadOnlyList<LinkHolder>>(found.Select(ToHolder).ToList());
        }

        LinkHolder ToHolder(BsonDocument document) =>
            new(IdOf(document), document[linkName].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard));
    }

    public async Task<Result> EnsureIndexAsync(
        string entitySchemaName, string linkName, bool isUnique, CancellationToken cancellationToken = default)
    {
        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var result = await ExecuteAsync(collectionName, CreateAsync, cancellationToken);
        return result.IsSuccess ? result : Sanitize<bool>(result, "ensure-index").ToResult();


        Task<Result> CreateAsync(IMongoCollection<BsonDocument> records) =>
            CreateIndexAsync(records, linkName, isUnique, cancellationToken);
    }

    private async Task<Result> CreateIndexAsync(
        IMongoCollection<BsonDocument> records, string linkName, bool isUnique, CancellationToken cancellationToken)
    {
        var name = $"{records.CollectionNamespace?.FullName}/{linkName}";
        if (_indexes.IsCreated(name))
        {
            return Result.Ok();
        }

        var model = LinkIndexes.Create(linkName, isUnique);
        await records.Indexes.CreateOneAsync(model, cancellationToken: cancellationToken);
        _indexes.Add(name);
        return Result.Ok();
    }

    private static ProjectionDefinition<BsonDocument> Only(string linkName) =>
        Builders<BsonDocument>.Projection.Include(RecordDocumentFields.Id).Include(linkName);

    private Result<T> Sanitize<T>(ResultBase result, string operation)
    {
        _logger.LogRecordQueryFailure(null, operation);
        return Result.Fail<T>(new UnexpectedError(FailureMessage));
    }

    private Result<T> Sanitize<T>(Result<T> result, string operation)
    {
        var isAnswer = result.IsSuccess || result.HasError<ConflictError>() || result.HasError<LinkMissingError>();

        return isAnswer ? result : Sanitize<T>((ResultBase)result, operation);
    }

    private static Guid IdOf(BsonDocument document) =>
        document[RecordDocumentFields.Id].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard);
}