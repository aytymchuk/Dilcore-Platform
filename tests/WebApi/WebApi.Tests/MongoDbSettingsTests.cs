using Dilcore.WebApi.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace Dilcore.WebApi.Tests;

[TestFixture]
public class MongoDbSettingsTests
{
    private const string ConnectionString = "mongodb://localhost:27017";

    [Test]
    public void AddDomainModules_MongoDbSettingsConfigured_DoesNotThrow()
    {
        // Arrange
        var builder = CreateBuilder(CreateMongoDbSettingsConfiguration());

        // Act & Assert
        Should.NotThrow(AddConfiguredDomainModules);

        void AddConfiguredDomainModules() => builder.AddDomainModules();
    }

    [Test]
    public void AddDomainModules_MissingMongoDbSettings_Throws()
    {
        // Arrange
        var builder = CreateBuilder([]);

        // Act & Assert
        Should.Throw<InvalidOperationException>(AddMissingDomainModules)
            .Message.ShouldContain("MongoDbSettings");

        void AddMissingDomainModules() => builder.AddDomainModules();
    }

    [Test]
    public void AddDomainModules_OnlyConnectionStringsMongoDb_Throws()
    {
        // Arrange
        var builder = CreateBuilder(CreateConnectionStringsConfiguration());

        // Act & Assert
        Should.Throw<InvalidOperationException>(AddConnectionStringDomainModules)
            .Message.ShouldContain("MongoDbSettings");

        void AddConnectionStringDomainModules() => builder.AddDomainModules();
    }

    [Test]
    public void AddDomainModules_EmptyMongoDbSettingsConnectionString_Throws()
    {
        // Arrange
        var builder = CreateBuilder(CreateEmptyMongoDbSettingsConfiguration());

        // Act & Assert
        Should.Throw<InvalidOperationException>(AddEmptyDomainModules)
            .Message.ShouldContain("MongoDbSettings");

        void AddEmptyDomainModules() => builder.AddDomainModules();
    }

    private static WebApplicationBuilder CreateBuilder(Dictionary<string, string?> configuration)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(configuration);
        return builder;
    }

    private static Dictionary<string, string?> CreateMongoDbSettingsConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["MongoDbSettings:ConnectionString"] = ConnectionString
        };
    }

    private static Dictionary<string, string?> CreateConnectionStringsConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["ConnectionStrings:MongoDb"] = ConnectionString
        };
    }

    private static Dictionary<string, string?> CreateEmptyMongoDbSettingsConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["MongoDbSettings:ConnectionString"] = " "
        };
    }
}