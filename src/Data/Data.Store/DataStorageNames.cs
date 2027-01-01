namespace Dilcore.Data.Store;

/// <summary>
/// Builds MongoDB database and collection names for tenant-scoped Data module records.
/// </summary>
public static class DataStorageNames
{
    public const string DatabaseSuffix = "data";

    /// <summary>Which entity each record id belongs to. No schema name starts with an underscore.</summary>
    public const string RecordIdsCollectionName = "_recordIds";

    public static string DatabaseName(string storagePrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePrefix);
        return $"{storagePrefix}_{DatabaseSuffix}";
    }

    public static string CollectionName(string schemaName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaName);
        return schemaName;
    }
}