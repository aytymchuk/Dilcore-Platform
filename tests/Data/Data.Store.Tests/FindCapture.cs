using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store.Tests;

internal sealed class FindCapture
{
    public CancellationToken Token { get; private set; }

    public void Record(
        FilterDefinition<BsonDocument> _,
        FindOptions<BsonDocument, BsonDocument>? __,
        CancellationToken token)
    {
        Token = token;
    }
}