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
    private const string OutdatedRecordMessage = "The record was changed since it was read.";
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
        WriteRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var document = BuildDocument(request);
        if (document.IsFailed)
        {
            return Sanitize(request.Id, "insert");
        }

        var result = await InsertWithClaimAsync(request, document.Value, cancellationToken);

        return ToStoredRecord(MapWriteResult(result, request.Id, "insert", DuplicateRecordMessage), request);
    }

    public async Task<Result> UpdateAsync(
        WriteRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var document = BuildDocument(request);
        if (document.IsFailed)
        {
            return Sanitize(request.Id, "update");
        }

        var collectionName = DataStorageNames.CollectionName(request.EntitySchemaName);
        var result = await ExecuteAsync(collectionName, ExecuteReplaceAsync, cancellationToken);

        return MapWriteResult(result, request.Id, "update", OutdatedRecordMessage);

        Task<Result> ExecuteReplaceAsync(IMongoCollection<BsonDocument> collection) =>
            ReplaceDocumentAsync(collection, document.Value, request, cancellationToken);
    }

    public async Task<Result> DeleteAsync(
        string entitySchemaName,
        Guid id,
        long eTag,
        CancellationToken cancellationToken = default)
    {
        var result = await DeleteWithClaimAsync(entitySchemaName, id, eTag, cancellationToken);

        return MapWriteResult(result, id, "delete", OutdatedRecordMessage);
    }

    // The record goes first: a record without a claim would let another entity take its id.
    private async Task<Result> DeleteWithClaimAsync(
        string entitySchemaName, Guid id, long eTag, CancellationToken cancellationToken)
    {
        var collectionName = DataStorageNames.CollectionName(entitySchemaName);
        var deleted = await ExecuteAsync(collectionName, ExecuteDeleteAsync, cancellationToken);
        if (deleted.IsFailed)
        {
            return deleted;
        }

        return await ExecuteAsync(DataStorageNames.RecordIdsCollectionName, ExecuteReleaseAsync, cancellationToken);

        Task<Result> ExecuteDeleteAsync(IMongoCollection<BsonDocument> collection) =>
            DeleteDocumentAsync(collection, id, eTag, cancellationToken);

        Task<Result> ExecuteReleaseAsync(IMongoCollection<BsonDocument> collection) =>
            ReleaseIdAsync(collection, entitySchemaName, id, cancellationToken);
    }

    // The id is claimed first: a collection refuses only the ids of its own entity.
    private async Task<Result> InsertWithClaimAsync(
        WriteRecordRequest request,
        BsonDocument document,
        CancellationToken cancellationToken)
    {
        var claimed = await ExecuteAsync(DataStorageNames.RecordIdsCollectionName, ExecuteClaimAsync, cancellationToken);
        if (claimed.IsFailed)
        {
            return claimed;
        }

        var collectionName = DataStorageNames.CollectionName(request.EntitySchemaName);
        return await ExecuteAsync(collectionName, ExecuteInsertAsync, cancellationToken);

        Task<Result> ExecuteClaimAsync(IMongoCollection<BsonDocument> collection) =>
            ClaimIdAsync(collection, request, cancellationToken);

        Task<Result> ExecuteInsertAsync(IMongoCollection<BsonDocument> collection) =>
            InsertDocumentAsync(collection, document, request.Id, cancellationToken);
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
    private Result<BsonDocument> BuildDocument(WriteRecordRequest request)
    {
        var fields = (JObject)request.Record.DeepClone();
        fields.Remove(SystemFieldNames.Id);
        var values = fields.ToBson(_converter, ConversionOptions);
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
    private static Result<JObject> ToStoredRecord(Result inserted, WriteRecordRequest request)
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

    // One atomic upsert. A claim of the same entity matches, so a record that was not stored can be sent
    // again. A claim of another entity does not match, and its id refuses the new one.
    private async Task<Result> ClaimIdAsync(
        IMongoCollection<BsonDocument> collection,
        WriteRecordRequest request,
        CancellationToken cancellationToken)
    {
        var id = new BsonBinaryData(request.Id, GuidRepresentation.Standard);
        var filter = ClaimFilter(request.EntitySchemaName, request.Id);
        var update = Builders<BsonDocument>.Update.SetOnInsert(RecordDocumentFields.Id, id);
        try
        {
            await collection.UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
            return Result.Ok();
        }
        catch (MongoWriteException ex) when (IsDuplicateKey(ex))
        {
            return Duplicate(request.Id);
        }
    }

    private static async Task<Result> ReleaseIdAsync(
        IMongoCollection<BsonDocument> collection,
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken)
    {
        await collection.DeleteOneAsync(ClaimFilter(entitySchemaName, id), cancellationToken);
        return Result.Ok();
    }

    private static FilterDefinition<BsonDocument> ClaimFilter(string entitySchemaName, Guid id) =>
        IdFilter(id) & Builders<BsonDocument>.Filter.Eq(RecordDocumentFields.Entity, entitySchemaName);

    private static FilterDefinition<BsonDocument> IdFilter(Guid id) =>
        Builders<BsonDocument>.Filter.Eq(
            RecordDocumentFields.Id, new BsonBinaryData(id, GuidRepresentation.Standard));

    private static FilterDefinition<BsonDocument> VersionFilter(Guid id, long eTag) =>
        IdFilter(id) & Builders<BsonDocument>.Filter.Eq(SystemFieldNames.ETag, new BsonInt64(eTag));

    private static async Task<Result> DeleteDocumentAsync(
        IMongoCollection<BsonDocument> collection,
        Guid id,
        long eTag,
        CancellationToken cancellationToken)
    {
        var deleted = await collection.DeleteOneAsync(VersionFilter(id, eTag), cancellationToken);

        return deleted.DeletedCount > 0 ? Result.Ok() : Result.Fail(new ConflictError(OutdatedRecordMessage));
    }

    private Result Duplicate(Guid recordId)
    {
        _logger.LogDuplicateRecordId(recordId);
        return Result.Fail(new ConflictError(DuplicateRecordMessage));
    }

    private static bool IsDuplicateKey(MongoWriteException exception) =>
        exception.WriteError?.Category == ServerErrorCategory.DuplicateKey;

    private static async Task<Result<StoredRecord?>> FindByIdAsync(
        IMongoCollection<BsonDocument> collection,
        Guid id,
        CancellationToken cancellationToken)
    {
        var options = new FindOptions<BsonDocument, BsonDocument> { Limit = 1 };
        using var cursor = await collection.FindAsync(IdFilter(id), options, cancellationToken);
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
        catch (MongoWriteException ex) when (IsDuplicateKey(ex))
        {
            return Duplicate(recordId);
        }
    }

    // The eTag in the filter keeps a write made in between from being overwritten.
    private static async Task<Result> ReplaceDocumentAsync(
        IMongoCollection<BsonDocument> collection,
        BsonDocument document,
        WriteRecordRequest request,
        CancellationToken cancellationToken)
    {
        var filter = VersionFilter(request.Id, request.ETag - 1);
        var replaced = await collection.ReplaceOneAsync(filter, document, cancellationToken: cancellationToken);

        return replaced.MatchedCount > 0 ? Result.Ok() : Result.Fail(new ConflictError(OutdatedRecordMessage));
    }

    private Result MapWriteResult(Result result, Guid recordId, string operation, string conflictMessage)
    {
        if (result.IsSuccess)
        {
            return result;
        }

        if (IsDuplicateConflict(result))
        {
            return Result.Fail(new ConflictError(conflictMessage));
        }

        return Sanitize(recordId, operation);
    }

    private Result Sanitize(Guid recordId, string operation)
    {
        _logger.LogRecordStorageFailure(null, operation, recordId);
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