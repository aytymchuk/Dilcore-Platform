using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Store;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.Tenancy.Core.Abstractions;
using Dilcore.Tenancy.Domain;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.Infrastructure.BaseIntegrationTest;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>
/// Verifies that tenants with similar names receive distinct storage identifiers and separate Blueprints databases.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TenantStorageIsolationTests
{
    private CustomWebApplicationFactory _factory = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new CustomWebApplicationFactory();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task CreateTenants_WithSameNamePrefix_UseSeparateBlueprintsDatabases()
    {
        // Arrange
        var userId = $"storage-iso-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = userId;
        await SeedUserAsync(_factory, userId);

        // Act
        var tenantA = await CreateTenantAsync($"Acme Alpha {Guid.CreateVersion7():N}"[..20]);
        var tenantB = await CreateTenantAsync($"Acme Beta {Guid.CreateVersion7():N}"[..19]);
        await CreateEntityAsync(tenantA.SystemName, "Alpha Order");
        await CreateEntityAsync(tenantB.SystemName, "Beta Order");

        // Assert
        tenantA.StorageIdentifier.ShouldNotBe(tenantB.StorageIdentifier);
        AssertIdentifierFormat(tenantA.StorageIdentifier);
        AssertIdentifierFormat(tenantB.StorageIdentifier);
        await AssertSeparateDatabasesAsync(tenantA.StorageIdentifier, tenantB.StorageIdentifier);
    }

    [Test]
    public async Task StoreAsync_WhenDuplicateStorageIdentifierInMongoDb_ReturnsDuplicateStorageIdentifierError()
    {
        // Arrange
        var userId = $"storage-dup-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = userId;
        await SeedUserAsync(_factory, userId);
        var existing = await CreateTenantAsync($"Acme Dup {Guid.CreateVersion7():N}"[..18]);

        // Act
        var duplicateIdResult = await StoreDirectAsync(NewTenant($"other-{Guid.CreateVersion7():N}", existing.StorageIdentifier));
        var duplicateNameResult = await StoreDirectAsync(NewTenant(existing.SystemName, $"acme-{Guid.CreateVersion7():N}"[..17]));

        // Assert
        duplicateIdResult.HasError<DuplicateStorageIdentifierError>().ShouldBeTrue();
        duplicateNameResult.IsFailed.ShouldBeTrue();
        duplicateNameResult.HasError<DuplicateStorageIdentifierError>().ShouldBeFalse();
    }

    private async Task<FluentResults.Result<Tenant>> StoreDirectAsync(Tenant tenant)
    {
        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        return await repository.StoreAsync(tenant);
    }

    private static Tenant NewTenant(string systemName, string storageIdentifier) => new()
    {
        Id = Guid.CreateVersion7(),
        SystemName = systemName,
        Name = "Duplicate Probe",
        StorageIdentifier = storageIdentifier,
        CreatedById = "storage-dup-user"
    };

    private async Task<Tenant> CreateTenantAsync(string displayName)
    {
        using var tenancy = _factory.CreateTypedClient<ITenancyClient>();
        var dto = await tenancy.Client.CreateTenantAsync(new CreateTenantDto { Name = displayName });
        return await LoadTenantAsync(dto.SystemName);
    }

    private async Task<Tenant> LoadTenantAsync(string systemName)
    {
        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        var loaded = await repository.GetBySystemNameAsync(systemName);
        loaded.IsSuccess.ShouldBeTrue();
        return loaded.Value.ShouldNotBeNull();
    }

    private async Task CreateEntityAsync(string tenantSystemName, string displayName)
    {
        _factory.FakeUser.TenantId = tenantSystemName;
        using var blueprints = _factory.CreateTypedClient<IBlueprintsClient>(tenantSystemName);
        var created = await blueprints.Client.SafeCreateEntityDefinitionAsync(
            new CreateEntityDefinitionDto { DisplayName = displayName });
        created.IsSuccess.ShouldBeTrue();
    }

    private static void AssertIdentifierFormat(string storageIdentifier)
    {
        storageIdentifier.ShouldStartWith("acme-");
        storageIdentifier.Length.ShouldBe(17);
    }

    private static async Task AssertSeparateDatabasesAsync(string storageIdA, string storageIdB)
    {
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        var dbA = GetDefinitions(client, storageIdA);
        var dbB = GetDefinitions(client, storageIdB);
        (await dbA.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty)).ShouldBe(1);
        (await dbB.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty)).ShouldBe(1);
    }

    private static IMongoCollection<BsonDocument> GetDefinitions(MongoClient client, string storageIdentifier) =>
        client.GetDatabase($"{storageIdentifier}_{MongoDbExtensions.DatabaseName}")
            .GetCollection<BsonDocument>(MongoDbExtensions.EntityDefinitionsCollectionName);
}