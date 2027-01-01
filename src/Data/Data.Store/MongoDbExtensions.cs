using Dilcore.MongoDB.DependencyInjection;
using Dilcore.MultiTenant.MongoDb;

namespace Dilcore.Data.Store;

/// <summary>
/// MongoDB configuration extensions for the Data module.
/// </summary>
public static class MongoDbExtensions
{
    /// <summary>
    /// Logical database name for the Data module.
    /// Combined with the tenant storage prefix, the physical name is <c>&lt;storage-prefix&gt;_data</c>.
    /// </summary>
    public const string DatabaseName = DataStorageNames.DatabaseSuffix;

    /// <summary>
    /// Adds the Data database. The physical database name is prefixed with the current tenant storage identifier.
    /// </summary>
    public static IMongoDbBuilder AddDataDatabase(this IMongoDbBuilder builder, string clusterName)
    {
        builder.AddDatabase(DatabaseName, ConfigureDatabase);
        return builder;

        void ConfigureDatabase(IMongoDatabaseBuilder database)
        {
            database.OnCluster(clusterName);
            database.WithNamespacePrefixResolver<TenantDatabasePrefixResolver>();
        }
    }
}