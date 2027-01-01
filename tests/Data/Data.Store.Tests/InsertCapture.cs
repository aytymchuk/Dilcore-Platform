using MongoDB.Bson;
using MongoDB.Driver;

namespace Dilcore.Data.Store.Tests;

internal sealed class InsertCapture
{
    public BsonDocument? Document { get; private set; }
    public CancellationToken Token { get; private set; }

    public void Record(BsonDocument document, InsertOneOptions? _, CancellationToken token)
    {
        Document = document;
        Token = token;
    }
}