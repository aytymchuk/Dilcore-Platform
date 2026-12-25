using MongoDB.Driver;

namespace Dilcore.MongoDb.Migrations;

/// <summary>
/// Drops legacy indexes that are replaced by a later index definition.
/// </summary>
public static class MongoIndexManagerExtensions
{
    private const int IndexNotFound = 27;
    private const int NamespaceNotFound = 26;

    /// <summary>
    /// Drops each named index. A missing index or collection is treated as success.
    /// </summary>
    public static async Task DropIndexesIfExistAsync<TDocument>(
        this IMongoIndexManager<TDocument> indexes,
        IReadOnlyCollection<string> names,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(indexes);
        ArgumentNullException.ThrowIfNull(names);

        foreach (var name in names)
        {
            await DropIndexIfExistsAsync(indexes, name, cancellationToken);
        }
    }

    private static async Task DropIndexIfExistsAsync<TDocument>(
        IMongoIndexManager<TDocument> indexes,
        string name,
        CancellationToken cancellationToken)
    {
        try
        {
            await indexes.DropOneAsync(name, cancellationToken);
        }
        catch (MongoCommandException exception) when (IsMissingIndex(exception))
        {
            // The legacy index or collection is already gone.
        }
    }

    private static bool IsMissingIndex(MongoCommandException exception)
    {
        var codeName = exception.CodeName;
        if (codeName is "IndexNotFound" or "NamespaceNotFound")
        {
            return true;
        }

        return exception.Code is IndexNotFound or NamespaceNotFound;
    }
}
