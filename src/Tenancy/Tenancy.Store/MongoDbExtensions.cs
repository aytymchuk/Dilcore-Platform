using Dilcore.MongoDB.DependencyInjection;

namespace Dilcore.Tenancy.Store;

/// <summary>
/// MongoDB configuration extensions for Tenancy module.
/// </summary>
public static class MongoDbExtensions
{
    /// <summary>
    /// Database name for Tenancy module.
    /// </summary>
    public const string DatabaseName = "Tenancy";

    /// <summary>
    /// Collection name for Tenants.
    /// </summary>
    public const string TenantsCollectionName = "tenants";

    /// <summary>
    /// Adds the Tenancy database and tenant document binding.
    /// </summary>
    /// <param name="builder">The MongoDB builder.</param>
    /// <param name="clusterName">The cluster that hosts the database.</param>
    /// <returns>The builder for chaining.</returns>
    public static IMongoDbBuilder AddTenancyDatabase(this IMongoDbBuilder builder, string clusterName)
    {
        builder.AddDatabase(DatabaseName, ConfigureDatabase);

        void ConfigureDatabase(IMongoDatabaseBuilder database)
        {
            database.OnCluster(clusterName);
            database.AddDocumentBinding<TenantDocument>(TenantsCollectionName, ConfigureBinding);
        }

        static void ConfigureBinding(IMongoDocumentBindingBuilder<TenantDocument> binding)
        {
            binding.WithCollectionName(TenantsCollectionName);
            binding.WithGuidIdGeneration(GuidIdGenerationStrategy.SequentialVersion7);
            binding.WithSoftDelete();
            binding.WithIndexes(CreateIndexes());
        }

        return builder;
    }

    /// <summary>
    /// Name of the unique partial index on <see cref="TenantDocument.SystemName"/>.
    /// </summary>
    internal const string SystemNameIndexName = "tenants_system_name";

    /// <summary>
    /// Name of the unique partial index on <see cref="TenantDocument.StorageIdentifier"/>.
    /// </summary>
    internal const string StorageIdentifierIndexName = "tenants_storage_identifier";

    internal static CreateIndexModel<TenantDocument>[] CreateIndexes()
    {
        return
        [
            CreateUniqueActiveIndex(x => x.SystemName, SystemNameIndexName),
            CreateUniqueActiveIndex(x => x.StorageIdentifier, StorageIdentifierIndexName)
        ];
    }

    private static CreateIndexModel<TenantDocument> CreateUniqueActiveIndex(
        System.Linq.Expressions.Expression<Func<TenantDocument, object>> field,
        string name)
    {
        return new CreateIndexModel<TenantDocument>(
            Builders<TenantDocument>.IndexKeys.Ascending(field),
            new CreateIndexOptions<TenantDocument>
            {
                Name = name,
                Unique = true,
                Collation = new Collation("en", strength: CollationStrength.Secondary),
                PartialFilterExpression = Builders<TenantDocument>.Filter.Eq(x => x.IsDeleted, false)
            });
    }

    /// <summary>
    /// Default camelCase unique index replaced by the partial system-name index.
    /// </summary>
    internal static readonly string[] LegacyIndexNames = ["systemName_1"];
}