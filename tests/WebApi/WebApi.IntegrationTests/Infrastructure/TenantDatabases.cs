using Dilcore.Tenancy.Actors.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

/// <summary>Reaches the database a workspace has for one module, past the API.</summary>
internal static class TenantDatabases
{
    public static async Task<string> StorageIdentifierAsync(CustomWebApplicationFactory factory, string workspace)
    {
        using var scope = factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var tenant = await grainFactory.GetGrain<ITenantGrain>(workspace).GetAsync();
        return tenant.ShouldNotBeNull().StorageIdentifier;
    }

    public static async Task<IMongoDatabase> OpenAsync(
        CustomWebApplicationFactory factory, string workspace, string databaseName)
    {
        var prefix = await StorageIdentifierAsync(factory, workspace);
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        return client.GetDatabase($"{prefix}_{databaseName}");
    }
}