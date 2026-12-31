using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Domain;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Keys;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store.Repositories;

public class RecordRepository : BsonDocumentRepository, IRecordRepository
{
    private const string DuplicateRecordMessage = "A record with the specified identifier already exists.";
    private const string SanitizedStorageFailureMessage = "Record storage operation failed.";

    private readonly ILogger<RecordRepository> _logger;

    public RecordRepository(
        IMongoDbCollectionFactory collectionFactory,
        ILogger<RecordRepository> logger)
        : base(new MongoDatabaseKey(MongoDbExtensions.DatabaseName), collectionFactory)
    {
        _logger = logger;
    }

    public async Task<Result<StoredRecord?>> GetByIdAsync(
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        Task<Result<StoredRecord?>> ExecuteFindAsync(IMongoCollection<BsonDocument> collection) =>
            FindByIdAsync(collection, id, cancellationToken);

        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteFindAsync, cancellationToken);

        return SanitizeRecordResult(result, "get-by-id", id);
    }

    public async Task<Result<StoredRecord>> InsertAsync(
        InsertRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var document = BuildInsertDocument(request);
        var collectionName = DataStorageNames.CollectionName(request.EntitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteInsertAsync, cancellationToken);

        return MapInsertResult(result, request);

        Task<Result> ExecuteInsertAsync(IMongoCollection<BsonDocument> collection) =>
            InsertDocumentAsync(collection, document, request.Id, cancellationToken);
    }

    public async Task<Result<bool>> HasAnyAsync(
        string entitySchemaName,
        CancellationToken cancellationToken = default)
    {
        Task<Result<bool>> ExecuteHasAnyAsync(IMongoCollection<BsonDocument> collection) =>
            CheckHasAnyAsync(collection, cancellationToken);

        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteHasAnyAsync, cancellationToken);

        return SanitizeQueryResult(result, "has-any");
    }

    private static BsonDocument BuildInsertDocument(InsertRecordRequest request) =>
        RecordBsonConverter.ToBsonDocument(
            request.Id,
            request.ETag,
            request.CreatedAt,
            request.UpdatedAt,
            request.DataJson,
            request.Fields);

    private static async Task<Result<StoredRecord?>> FindByIdAsync(
        IMongoCollection<BsonDocument> collection,
        Guid id,
        CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.Eq(RecordDocumentFields.Id, RecordBsonConverter.ToStandardUuid(id));
        var options = new FindOptions<BsonDocument, BsonDocument> { Limit = 1 };
        using var cursor = await collection.FindAsync(filter, options, cancellationToken);
        var document = await ReadFirstOrDefaultAsync(cursor, cancellationToken);
        return Result.Ok(document is null ? null : RecordBsonConverter.ToStoredRecord(document));
    }

    private async Task<Result> InsertDocumentAsync(
        IMongoCollection<BsonDocument> collection,
        BsonDocument document,
        Guid recordId,
        CancellationToken cancellationToken)
    {
        try
        {
            await collection.InsertOneAsync(document, options: null, cancellationToken);
            return Result.Ok();
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            _logger.LogDuplicateRecordId(recordId);
            return Result.Fail(new ConflictError(DuplicateRecordMessage));
        }
    }

    private static async Task<Result<bool>> CheckHasAnyAsync(
        IMongoCollection<BsonDocument> collection,
        CancellationToken cancellationToken)
    {
        var projection = Builders<BsonDocument>.Projection.Include(RecordDocumentFields.Id);
        var options = new FindOptions<BsonDocument, BsonDocument> { Limit = 1, Projection = projection };
        using var cursor = await collection.FindAsync(FilterDefinition<BsonDocument>.Empty, options, cancellationToken);
        var first = await ReadFirstOrDefaultAsync(cursor, cancellationToken);
        return Result.Ok(first is not null);
    }

    private static async Task<BsonDocument?> ReadFirstOrDefaultAsync(
        IAsyncCursor<BsonDocument> cursor,
        CancellationToken cancellationToken)
    {
        BsonDocument? found = null;
        while (found is null && await cursor.MoveNextAsync(cancellationToken))
        {
            found = FirstInBatch(cursor.Current);
        }

        return found;
    }

    private static BsonDocument? FirstInBatch(IEnumerable<BsonDocument> batch)
    {
        foreach (var document in batch)
        {
            return document;
        }

        return null;
    }

    private Result<StoredRecord> MapInsertResult(Result result, InsertRecordRequest request)
    {
        if (result.IsSuccess)
        {
            return Result.Ok(new StoredRecord(
                request.Id,
                request.ETag,
                request.CreatedAt,
                request.UpdatedAt,
                request.DataJson));
        }

        if (IsDuplicateConflict(result))
        {
            return Result.Fail<StoredRecord>(new ConflictError(DuplicateRecordMessage));
        }

        _logger.LogRecordStorageFailure(null, "insert", request.Id);
        return Result.Fail<StoredRecord>(new UnexpectedError(SanitizedStorageFailureMessage));
    }

    private static bool IsDuplicateConflict(ResultBase result) =>
        result.HasError<ConflictError>() || result.HasError<DuplicateKeyError>();

    private Result<StoredRecord?> SanitizeRecordResult(
        Result<StoredRecord?> result,
        string operation,
        Guid recordId)
    {
        if (result.IsSuccess)
        {
            return result;
        }

        _logger.LogRecordStorageFailure(null, operation, recordId);
        return Result.Fail<StoredRecord?>(new UnexpectedError(SanitizedStorageFailureMessage));
    }

    private Result<bool> SanitizeQueryResult(Result<bool> result, string operation)
    {
        if (result.IsSuccess)
        {
            return result;
        }

        _logger.LogRecordQueryFailure(null, operation);
        return Result.Fail<bool>(new UnexpectedError(SanitizedStorageFailureMessage));
    }
}