namespace Dilcore.Data.Store;

/// <summary>
/// Builds MongoDB database and collection names for tenant-scoped Data module records.
/// </summary>
public static class DataStorageNames
{
    public const string DatabaseSuffix = "data";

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