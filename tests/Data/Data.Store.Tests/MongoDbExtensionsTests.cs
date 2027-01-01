using Dilcore.MongoDB.DependencyInjection;
using Dilcore.MultiTenant.MongoDb;
using Moq;
using Shouldly;

namespace Dilcore.Data.Store.Tests;

[TestFixture]
public class MongoDbExtensionsTests
{
    [Test]
    public void AddDataDatabase_RegistersDataDatabaseWithTenantPrefixResolver()
    {
        // Arrange
        var databaseBuilder = CreateDatabaseBuilder();
        var mongoBuilder = CreateMongoBuilder(databaseBuilder.Object);

        // Act
        var result = mongoBuilder.Object.AddDataDatabase("primary");

        // Assert
        result.ShouldBe(mongoBuilder.Object);
        MongoDbExtensions.DatabaseName.ShouldBe(DataStorageNames.DatabaseSuffix);
        databaseBuilder.Verify(x => x.OnCluster("primary"), Times.Once);
        databaseBuilder.Verify(x => x.WithNamespacePrefixResolver<TenantDatabasePrefixResolver>(), Times.Once);
    }

    private static Mock<IMongoDatabaseBuilder> CreateDatabaseBuilder()
    {
        var databaseBuilder = new Mock<IMongoDatabaseBuilder>();
        databaseBuilder.Setup(x => x.OnCluster(It.IsAny<string>())).Returns(databaseBuilder.Object);
        databaseBuilder
            .Setup(x => x.WithNamespacePrefixResolver<TenantDatabasePrefixResolver>())
            .Returns(databaseBuilder.Object);
        return databaseBuilder;
    }

    private static Mock<IMongoDbBuilder> CreateMongoBuilder(IMongoDatabaseBuilder databaseBuilder)
    {
        var mongoBuilder = new Mock<IMongoDbBuilder>();
        mongoBuilder
            .Setup(x => x.AddDatabase(MongoDbExtensions.DatabaseName, It.IsAny<Action<IMongoDatabaseBuilder>>()))
            .Callback<string, Action<IMongoDatabaseBuilder>>(InvokeConfigure)
            .Returns(mongoBuilder.Object);
        return mongoBuilder;

        void InvokeConfigure(string _, Action<IMongoDatabaseBuilder> configure) => configure(databaseBuilder);
    }
}