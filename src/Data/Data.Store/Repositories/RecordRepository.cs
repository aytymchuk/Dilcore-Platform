using Dilcore.Data.Core.Abstractions;
using Dilcore.Domain.Abstractions;
using Dilcore.MongoDB.Abstractions;
using Dilcore.MongoDB.Abstractions.Json;
using Dilcore.MongoDB.Abstractions.Keys;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.MongoDB.NewtonsoftJson;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Store.Repositories;

public class RecordRepository : BsonDocumentRepository, IRecordRepository
{
    private const string DuplicateRecordMessage = "A record with the specified identifier already exists.";
    private const string SanitizedStorageFailureMessage = "Record storage operation failed.";

    private static readonly JsonBsonConversionOptions ConversionOptions = new() { InterpretExtendedJson = true };

    private readonly IBsonJsonConverter _converter;
    private readonly ILogger<RecordRepository> _logger;

    public RecordRepository(
        IMongoDbCollectionFactory collectionFactory,
        IBsonJsonConverter converter,
        ILogger<RecordRepository> logger)
        : base(new MongoDatabaseKey(MongoDbExtensions.DatabaseName), collectionFactory)
    {
        _converter = converter;
        _logger = logger;
    }

    public async Task<Result<JObject>> InsertAsync(
        InsertRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var document = BuildDocument(request);
        if (document.IsFailed)
        {
            return Sanitize(request.Id);
        }

        var collectionName = DataStorageNames.CollectionName(request.EntitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteInsertAsync, cancellationToken);

        return ToStoredRecord(MapInsertResult(result, request.Id), request);

        Task<Result> ExecuteInsertAsync(IMongoCollection<BsonDocument> collection) =>
            InsertDocumentAsync(collection, document.Value, request.Id, cancellationToken);
    }

    public async Task<Result<StoredRecord?>> FindAsync(
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteFindAsync, cancellationToken);

        return SanitizeQueryResult(result, "find");

        Task<Result<StoredRecord?>> ExecuteFindAsync(IMongoCollection<BsonDocument> collection) =>
            FindByIdAsync(collection, id, cancellationToken);
    }

    public async Task<Result<bool>> HasAnyAsync(
        string entitySchemaName,
        CancellationToken cancellationToken = default) =>
        await AnyAsync(entitySchemaName, FilterDefinition<BsonDocument>.Empty, "has-any", cancellationToken);

    // The document is flat: the system fields, then the record's own. "id" is stored as "_id".
    // The library reads the $date, $uuid and $numberDecimal markers as types.
    private Result<BsonDocument> BuildDocument(InsertRecordRequest request)
    {
        var values = request.Record.ToBson(_converter, ConversionOptions);
        if (values.IsFailed)
        {
            return values.ToResult<BsonDocument>();
        }

        var document = new BsonDocument
        {
            { RecordDocumentFields.Id, new BsonBinaryData(request.Id, GuidRepresentation.Standard) },
            { SystemFieldNames.ETag, new BsonInt64(request.ETag) },
            { SystemFieldNames.CreatedAt, new BsonDateTime(request.CreatedAt.UtcDateTime) },
            { SystemFieldNames.UpdatedAt, new BsonDateTime(request.UpdatedAt.UtcDateTime) }
        };
        return Result.Ok(document.AddRange(values.Value.AsBsonDocument));
    }

    // Answers the record under "id" again.
    private static Result<JObject> ToStoredRecord(Result inserted, InsertRecordRequest request)
    {
        if (inserted.IsFailed)
        {
            return inserted.ToResult<JObject>();
        }

        var record = new JObject { [SystemFieldNames.Id] = request.Id.ToString("D") };
        record.Merge(request.Record);
        return Result.Ok(record);
    }

    private async Task<Result<bool>> AnyAsync(
        string entitySchemaName,
        FilterDefinition<BsonDocument> filter,
        string operation,
        CancellationToken cancellationToken)
    {
        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteFindAsync, cancellationToken);

        return SanitizeQueryResult(result, operation);

        Task<Result<bool>> ExecuteFindAsync(IMongoCollection<BsonDocument> collection) =>
            FindAnyAsync(collection, filter, cancellationToken);
    }

    private static async Task<Result<bool>> FindAnyAsync(
        IMongoCollection<BsonDocument> collection,
        FilterDefinition<BsonDocument> filter,
        CancellationToken cancellationToken)
    {
        var projection = Builders<BsonDocument>.Projection.Include(RecordDocumentFields.Id);
        var options = new FindOptions<BsonDocument, BsonDocument> { Limit = 1, Projection = projection };
        using var cursor = await collection.FindAsync(filter, options, cancellationToken);
        var first = await cursor.FirstOrDefaultAsync(cancellationToken);
        return Result.Ok(first is not null);
    }

    private static async Task<Result<StoredRecord?>> FindByIdAsync(
        IMongoCollection<BsonDocument> collection,
        Guid id,
        CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.Eq(
            RecordDocumentFields.Id, new BsonBinaryData(id, GuidRepresentation.Standard));
        var options = new FindOptions<BsonDocument, BsonDocument> { Limit = 1 };
        using var cursor = await collection.FindAsync(filter, options, cancellationToken);
        var document = await cursor.FirstOrDefaultAsync(cancellationToken);

        return Result.Ok(document is null ? null : BsonRecordReader.Read(document));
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

    private Result MapInsertResult(Result result, Guid recordId)
    {
        if (result.IsSuccess)
        {
            return result;
        }

        if (IsDuplicateConflict(result))
        {
            return Result.Fail(new ConflictError(DuplicateRecordMessage));
        }

        return Sanitize(recordId);
    }

    private Result Sanitize(Guid recordId)
    {
        _logger.LogRecordStorageFailure(null, "insert", recordId);
        return Result.Fail(new UnexpectedError(SanitizedStorageFailureMessage));
    }

    private static bool IsDuplicateConflict(ResultBase result) =>
        result.HasError<ConflictError>() || result.HasError<DuplicateKeyError>();

    private Result<T> SanitizeQueryResult<T>(Result<T> result, string operation)
    {
        if (result.IsSuccess)
        {
            return result;
        }

        _logger.LogRecordQueryFailure(null, operation);
        return Result.Fail<T>(new UnexpectedError(SanitizedStorageFailureMessage));
    }
}