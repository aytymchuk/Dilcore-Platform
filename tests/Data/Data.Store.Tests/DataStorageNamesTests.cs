using Shouldly;

namespace Dilcore.Data.Store.Tests;

[TestFixture]
public class DataStorageNamesTests
{
    [TestCase("acme", "acme_data")]
    [TestCase("tenant_01", "tenant_01_data")]
    public void DatabaseName_ValidStoragePrefix_ReturnsPrefixedDataDatabaseName(string storagePrefix, string expected)
    {
        // Act
        var databaseName = DataStorageNames.DatabaseName(storagePrefix);

        // Assert
        databaseName.ShouldBe(expected);
    }

    [TestCase("")]
    [TestCase(" ")]
    public void DatabaseName_BlankStoragePrefix_ThrowsArgumentException(string storagePrefix)
    {
        // Act & Assert
        Should.Throw<ArgumentException>(ResolveDatabaseName);

        void ResolveDatabaseName() => DataStorageNames.DatabaseName(storagePrefix);
    }

    [TestCase("customer", "customer")]
    [TestCase("sales_order", "sales_order")]
    public void CollectionName_ValidSchemaName_ReturnsSchemaName(string schemaName, string expected)
    {
        // Act
        var collectionName = DataStorageNames.CollectionName(schemaName);

        // Assert
        collectionName.ShouldBe(expected);
    }

    [TestCase("")]
    [TestCase(" ")]
    public void CollectionName_BlankSchemaName_ThrowsArgumentException(string schemaName)
    {
        // Act & Assert
        Should.Throw<ArgumentException>(ResolveCollectionName);

        void ResolveCollectionName() => DataStorageNames.CollectionName(schemaName);
    }
}