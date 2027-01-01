using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store;

internal static class LinkIndexes
{
    private const string Prefix = "link_";

    /// <summary>A one-to-one link takes a record only once. A record without the link is not indexed then.</summary>
    public static CreateIndexModel<BsonDocument> Create(string linkName, bool isUnique)
    {
        var options = new CreateIndexOptions<BsonDocument> { Name = Prefix + linkName };
        if (isUnique)
        {
            options.Unique = true;
            options.PartialFilterExpression = Builders<BsonDocument>.Filter.Type(linkName, BsonType.Binary);
        }

        return new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending(linkName), options);
    }

    /// <summary>True when a link index refused the write.</summary>
    public static bool Refused(MongoWriteException exception) =>
        exception.WriteError.Message.Contains($"index: {Prefix}", StringComparison.Ordinal);
}