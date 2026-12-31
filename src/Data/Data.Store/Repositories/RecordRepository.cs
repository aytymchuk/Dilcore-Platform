using Dilcore.Data.Core.Abstractions;
using Dilcore.Data.Domain;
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
using Newtonsoft.Json;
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

    public async Task<Result<bool>> ExistsAsync(
        string entitySchemaName,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<BsonDocument>.Filter.Eq(RecordDocumentFields.Id, ToStandardUuid(id));

        return await AnyAsync(entitySchemaName, filter, "exists", cancellationToken);
    }

    public async Task<Result> InsertAsync(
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

        return MapInsertResult(result, request.Id);

        Task<Result> ExecuteInsertAsync(IMongoCollection<BsonDocument> collection) =>
            InsertDocumentAsync(collection, document.Value, request.Id, cancellationToken);
    }

    public async Task<Result<bool>> HasAnyAsync(
        string entitySchemaName,
        CancellationToken cancellationToken = default) =>
        await AnyAsync(entitySchemaName, FilterDefinition<BsonDocument>.Empty, "has-any", cancellationToken);

    // The library turns the JSON into BSON; its $date, $uuid and $numberDecimal markers give the types.
    private Result<BsonDocument> BuildDocument(InsertRecordRequest request)
    {
        var data = ReadJson(request.DataJson).ToBson(_converter, ConversionOptions);
        if (data.IsFailed)
        {
            return data.ToResult<BsonDocument>();
        }

        return Result.Ok(new BsonDocument
        {
            { RecordDocumentFields.Id, ToStandardUuid(request.Id) },
            { RecordDocumentFields.ETag, new BsonInt64(request.ETag) },
            { RecordDocumentFields.CreatedAt, new BsonDateTime(request.CreatedAt.UtcDateTime) },
            { RecordDocumentFields.UpdatedAt, new BsonDateTime(request.UpdatedAt.UtcDateTime) },
            { RecordDocumentFields.Data, data.Value }
        });
    }

    private static JObject ReadJson(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        return JObject.Load(reader);
    }

    private static BsonBinaryData ToStandardUuid(Guid id) => new(id, GuidRepresentation.Standard);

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