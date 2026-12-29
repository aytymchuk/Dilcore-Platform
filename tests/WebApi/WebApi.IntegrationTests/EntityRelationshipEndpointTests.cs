using Dilcore.Blueprints.Store;
using Dilcore.Tenancy.Actors.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class EntityRelationshipEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"rel-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"rel-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = _tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
    }

    [SetUp]
    public void SetUp()
    {
        var typedClient = _factory.CreateTypedClient<IBlueprintsClient>(_tenantId);
        _disposableClient = typedClient;
        _client = typedClient.Client;
    }

    [TearDown]
    public void TearDown()
    {
        _disposableClient.Dispose();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task Delete_ShouldReturn409AndKeepTheEntity_WhenItHasRelationships()
    {
        // Arrange
        var (orderId, customerId) = await CreateRelatedPairAsync();

        // Act
        var result = await _client.SafeDeleteEntityDefinitionAsync(customerId);

        // Assert
        AssertFailed(result, 409);
        result.Errors.ShouldContain(error => error.Message.Contains("cannot be deleted"));
        (await _client.SafeGetEntityDefinitionAsync(customerId)).IsSuccess.ShouldBeTrue();
        (await _client.SafeGetEntityDefinitionAsync(orderId)).IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task RemoveReference_ShouldRemoveBothSides_WhenStoredBeforeOwnership()
    {
        // Arrange
        var (order, customer, orderId, customerId) = OldRelationshipDocuments.Create();
        await InsertAsync(order, customer);

        // Act
        var result = await _client.SafeRemoveEntityReferenceAsync(customerId, "purchases");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        await AssertWithoutReferencesAsync(orderId);
        await AssertWithoutReferencesAsync(customerId);
    }

    [Test]
    public async Task Get_ShouldShowNamesFromTheRelatedEntity_WhenStoredWithoutNames()
    {
        // Arrange
        var (order, customer, orderId, customerId) = OldRelationshipDocuments.Create();
        await InsertAsync(order, customer);

        // Act
        var result = await _client.SafeGetEntityDefinitionAsync(orderId);

        // Assert
        var related = (await _client.SafeGetEntityDefinitionAsync(customerId)).Value;
        var side = result.Value.References.Single();
        side.Name.ShouldBe(related.DisplayName);
        side.ReverseName.ShouldBe(result.Value.DisplayName);
        side.Description.ShouldBeNull();
    }

    [Test]
    public async Task Get_ShouldGiveTheSameRelationshipId_WhenStoredWithoutIds()
    {
        // Arrange
        var (order, customer, orderId, customerId) = OldRelationshipDocuments.Create();
        await InsertAsync(order, customer);
        var first = (await _client.SafeGetEntityDefinitionAsync(orderId)).Value.References.Single();

        // Act
        var second = (await _client.SafeGetEntityDefinitionAsync(orderId)).Value.References.Single();

        // Assert
        first.Id.ShouldNotBe(Guid.Empty);
        second.Id.ShouldBe(first.Id);
        var other = (await _client.SafeGetEntityDefinitionAsync(customerId)).Value.References.Single();
        other.Id.ShouldNotBe(first.Id);
    }

    private async Task<(Guid OrderId, Guid CustomerId)> CreateRelatedPairAsync()
    {
        var customer = await CreateNamedAsync("Customer");
        var order = await CreateNamedAsync("Order");
        var added = await _client.SafeAddEntityReferenceAsync(order, Reference(customer, "ManyToOne"));
        added.IsSuccess.ShouldBeTrue();
        return (order, customer);
    }

    private async Task<Guid> CreateNamedAsync(string prefix)
    {
        var request = NewCreateDto(displayName: $"{prefix} {Guid.CreateVersion7():N}");
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value.Id;
    }

    private async Task InsertAsync(params BsonDocument[] definitions)
    {
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        var database = client.GetDatabase($"{await ReadStorageIdentifierAsync()}_{MongoDbExtensions.DatabaseName}");
        var collection = database.GetCollection<BsonDocument>(MongoDbExtensions.EntityDefinitionsCollectionName);
        await collection.InsertManyAsync(definitions);
    }

    private async Task<string> ReadStorageIdentifierAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var tenant = await grainFactory.GetGrain<ITenantGrain>(_tenantId).GetAsync();
        return tenant!.StorageIdentifier;
    }

    private async Task AssertWithoutReferencesAsync(Guid id)
    {
        var entity = await _client.SafeGetEntityDefinitionAsync(id);
        entity.IsSuccess.ShouldBeTrue();
        entity.Value.References.ShouldBeEmpty();
    }
}