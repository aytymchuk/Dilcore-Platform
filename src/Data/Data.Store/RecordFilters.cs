using Dilcore.Domain.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store;

internal static class RecordFilters
{
    public static BsonBinaryData Uuid(Guid id) => new(id, GuidRepresentation.Standard);

    public static FilterDefinition<BsonDocument> ById(Guid id) =>
        Builders<BsonDocument>.Filter.Eq(RecordDocumentFields.Id, Uuid(id));

    public static FilterDefinition<BsonDocument> ByVersion(Guid id, long eTag) =>
        ById(id) & Builders<BsonDocument>.Filter.Eq(SystemFieldNames.ETag, new BsonInt64(eTag));

    // The type condition makes the partial index of a one-to-one link usable.
    public static FilterDefinition<BsonDocument> LinkingTo(string linkName, IEnumerable<Guid> targetIds) =>
        Builders<BsonDocument>.Filter.In(linkName, targetIds.Select(Uuid))
        & Builders<BsonDocument>.Filter.Type(linkName, BsonType.Binary);
}