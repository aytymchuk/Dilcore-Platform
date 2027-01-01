using Dilcore.Data.Core.Abstractions;
using Dilcore.Domain.Abstractions;
using Dilcore.MongoDB.Abstractions.Json;
using Dilcore.MongoDB.NewtonsoftJson;
using FluentResults;
using MongoDB.Bson;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Store;

internal static class RecordDocumentBuilder
{
    private static readonly JsonBsonConversionOptions ConversionOptions = new() { InterpretExtendedJson = true };

    // The document is flat: the system fields, then the record's own. "id" is stored as "_id".
    // The library reads the $date, $uuid and $numberDecimal markers as types.
    public static Result<BsonDocument> Build(WriteRecordRequest request, IBsonJsonConverter converter)
    {
        var fields = (JObject)request.Record.DeepClone();
        fields.Remove(SystemFieldNames.Id);
        var values = fields.ToBson(converter, ConversionOptions);
        if (values.IsFailed)
        {
            return values.ToResult<BsonDocument>();
        }

        var document = new BsonDocument
        {
            { RecordDocumentFields.Id, RecordFilters.Uuid(request.Id) },
            { SystemFieldNames.ETag, new BsonInt64(request.ETag) },
            { SystemFieldNames.CreatedAt, new BsonDateTime(request.CreatedAt.UtcDateTime) },
            { SystemFieldNames.UpdatedAt, new BsonDateTime(request.UpdatedAt.UtcDateTime) }
        };
        return Result.Ok(document.AddRange(values.Value.AsBsonDocument));
    }
}