using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store;

/// <summary>The registry of record ids, which keeps an id unique across the entities of a tenant.</summary>
internal static class RecordIdClaims
{
    public static FilterDefinition<BsonDocument> Filter(string entitySchemaName, Guid id) =>
        RecordFilters.ById(id)
        & Builders<BsonDocument>.Filter.Eq(RecordDocumentFields.Entity, entitySchemaName);

    // One atomic upsert. A claim of the same entity matches, so a record that was not stored can be sent
    // again. A claim of another entity does not match, and its id refuses the new one.
    public static UpdateDefinition<BsonDocument> Claim(Guid id) =>
        Builders<BsonDocument>.Update.SetOnInsert(RecordDocumentFields.Id, RecordFilters.Uuid(id));
}