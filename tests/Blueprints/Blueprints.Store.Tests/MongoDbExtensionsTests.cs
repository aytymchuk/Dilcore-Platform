using Dilcore.MongoDB.DependencyInjection;
using Dilcore.MultiTenant.MongoDb;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class MongoDbExtensionsTests
{
    [Test]
    public void AddBlueprintsDatabase_RegistersTenantPrefixedAndSystemDatabases()
    {
        // Arrange
        var builder = new Mock<IMongoDbBuilder>();
        var databases = CaptureDatabases(builder);

        // Act
        var returned = builder.Object.AddBlueprintsDatabase("primary");

        // Assert
        returned.ShouldBeSameAs(builder.Object);
        databases.Keys.ShouldBe([MongoDbExtensions.DatabaseName, MongoDbExtensions.SystemDatabaseName]);
    }

    [Test]
    public void AddBlueprintsDatabase_ConfiguresSystemDatabaseWithoutTenantPrefixOrSoftDelete()
    {
        // Arrange
        var builder = new Mock<IMongoDbBuilder>();
        var databases = CaptureDatabases(builder);
        var systemDatabase = new Mock<IMongoDatabaseBuilder>();
        var binding = CapturePendingBinding(systemDatabase);

        // Act
        builder.Object.AddBlueprintsDatabase("primary");
        databases[MongoDbExtensions.SystemDatabaseName](systemDatabase.Object);

        // Assert
        AssertSystemDatabaseConfig(systemDatabase, binding);
    }

    [Test]
    public void AddBlueprintsDatabase_ConfiguresEntityDefinitionsDatabaseWithTenantPrefix()
    {
        // Arrange
        var builder = new Mock<IMongoDbBuilder>();
        var databases = CaptureDatabases(builder);
        var tenantDatabase = new Mock<IMongoDatabaseBuilder>();

        // Act
        builder.Object.AddBlueprintsDatabase("primary");
        databases[MongoDbExtensions.DatabaseName](tenantDatabase.Object);

        // Assert
        tenantDatabase.Verify(x => x.OnCluster("primary"), Times.Once);
        tenantDatabase.Verify(x => x.WithNamespacePrefixResolver<TenantDatabasePrefixResolver>(), Times.Once);
    }

    private static Dictionary<string, Action<IMongoDatabaseBuilder>> CaptureDatabases(Mock<IMongoDbBuilder> builder)
    {
        var databases = new Dictionary<string, Action<IMongoDatabaseBuilder>>();
        builder
            .Setup(x => x.AddDatabase(It.IsAny<string>(), It.IsAny<Action<IMongoDatabaseBuilder>>()))
            .Callback(RecordDatabase)
            .Returns(builder.Object);
        return databases;

        void RecordDatabase(string name, Action<IMongoDatabaseBuilder> configure) => databases[name] = configure;
    }

    private static Mock<IMongoDocumentBindingBuilder<PendingRelationshipChangeDocument>> CapturePendingBinding(
        Mock<IMongoDatabaseBuilder> database)
    {
        var binding = new Mock<IMongoDocumentBindingBuilder<PendingRelationshipChangeDocument>>();
        database
            .Setup(x => x.AddDocumentBinding(
                MongoDbExtensions.PendingRelationshipChangesCollectionName,
                It.IsAny<Action<IMongoDocumentBindingBuilder<PendingRelationshipChangeDocument>>>()))
            .Callback(InvokeBinding)
            .Returns(database.Object);
        return binding;

        void InvokeBinding(
            string _,
            Action<IMongoDocumentBindingBuilder<PendingRelationshipChangeDocument>> configure) =>
            configure(binding.Object);
    }

    private static void AssertSystemDatabaseConfig(
        Mock<IMongoDatabaseBuilder> systemDatabase,
        Mock<IMongoDocumentBindingBuilder<PendingRelationshipChangeDocument>> binding)
    {
        systemDatabase.Verify(x => x.OnCluster("primary"), Times.Once);
        systemDatabase.Verify(x => x.WithNamespacePrefixResolver<TenantDatabasePrefixResolver>(), Times.Never);
        binding.Verify(
            x => x.WithCollectionName(MongoDbExtensions.PendingRelationshipChangesCollectionName), Times.Once);
        binding.Verify(x => x.WithGuidIdGeneration(GuidIdGenerationStrategy.SequentialVersion7), Times.Once);
        binding.Verify(x => x.WithSoftDelete(), Times.Never);
    }
}