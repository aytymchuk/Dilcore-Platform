using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Store;
using Dilcore.Tenancy.Actors.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using System.Text.Json;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class EntityDeletionEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"del-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"del-user-{Guid.CreateVersion7():N}";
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
    public void TearDown() => _disposableClient.Dispose();

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync() => await _factory.DisposeAsync();

    [Test]
    public async Task Delete_ShouldListEveryBlocker_AndSucceedAfterCleanup()
    {
        // Arrange
        var basis = await CreateNamedAsync("Basis");
        var derived = await CreateNamedAsync("Derived", basis);
        var order = await CreateNamedAsync("Order");
        var added = await _client.SafeAddEntityReferenceAsync(basis, Reference(order, "ManyToOne"));
        var side = added.Value.References.Single();

        // Act
        var blocked = await _client.SafeDeleteEntityDefinitionAsync(basis);

        // Assert
        AssertFailed(blocked, 409);
        var (total, items) = Blockers(blocked);
        total.ShouldBe(2);
        AssertItem(items[0], derived, "basedOn");
        AssertRelationshipItem(items[1], side);
        await CleanUpAndDeleteAsync(basis, derived, side.SchemaName);
    }

    [Test]
    public async Task Delete_ShouldListAtMostTenBlockers_WithTheTotal()
    {
        // Arrange
        var basis = await CreateNamedAsync("Basis");
        foreach (var index in Enumerable.Range(0, 11))
        {
            await CreateNamedAsync($"Derived {index}", basis);
        }

        // Act
        var blocked = await _client.SafeDeleteEntityDefinitionAsync(basis);

        // Assert
        var (total, items) = Blockers(blocked);
        total.ShouldBe(11);
        items.Length.ShouldBe(10);
    }

    [Test]
    public async Task Delete_ShouldSucceed_WhenRelatedOnlyToItself()
    {
        // Arrange
        var person = await CreateNamedAsync("Person");
        (await _client.SafeAddEntityReferenceAsync(person, Reference(person, "ManyToOne"))).IsSuccess.ShouldBeTrue();

        // Act
        var result = await _client.SafeDeleteEntityDefinitionAsync(person);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task AddReference_ShouldReturn409_WhenTheNameIsTaken()
    {
        // Arrange
        var order = await CreateNamedAsync("Order");
        var customer = await CreateNamedAsync("Customer");
        var request = Reference(customer, "ManyToOne");
        request.Name = "Buyer";
        (await _client.SafeAddEntityReferenceAsync(order, request)).IsSuccess.ShouldBeTrue();

        // Act
        var result = await _client.SafeAddEntityReferenceAsync(order, request);

        // Assert
        AssertFailed(result, 409);
    }

    [Test]
    public async Task Delete_ShouldNotList_AnEntityOfAnotherWorkspace()
    {
        // Arrange
        var basis = await CreateNamedAsync("Basis");
        await InsertIntoAnotherWorkspaceAsync(basedOn: basis);

        // Act
        var result = await _client.SafeDeleteEntityDefinitionAsync(basis);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private async Task InsertIntoAnotherWorkspaceAsync(Guid basedOn)
    {
        var workspace = $"del-other-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = workspace;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
        var id = await InsertDerivedAsync(workspace, basedOn);
        await AssertReadableAsync(workspace, id);
        _factory.FakeUser.TenantId = _tenantId;
    }

    // Written straight to storage: the API refuses a base from another workspace.
    private async Task<Guid> InsertDerivedAsync(string workspace, Guid basedOn)
    {
        var id = Guid.CreateVersion7();
        var definition = LegacyIndexDocuments.ActiveDefinition($"foreign{Guid.CreateVersion7():N}");
        definition["_id"] = new BsonBinaryData(id, GuidRepresentation.Standard);
        definition["extendsEntityId"] = new BsonBinaryData(basedOn, GuidRepresentation.Standard);
        var collection = await CollectionAsync(workspace);
        await collection.InsertOneAsync(definition);
        return id;
    }

    private async Task<IMongoCollection<BsonDocument>> CollectionAsync(string workspace)
    {
        using var scope = _factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var tenant = await grainFactory.GetGrain<ITenantGrain>(workspace).GetAsync();
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        var database = client.GetDatabase($"{tenant!.StorageIdentifier}_{MongoDbExtensions.DatabaseName}");
        return database.GetCollection<BsonDocument>(MongoDbExtensions.EntityDefinitionsCollectionName);
    }

    private async Task AssertReadableAsync(string workspace, Guid id)
    {
        using var other = _factory.CreateTypedClient<IBlueprintsClient>(workspace);
        (await other.Client.SafeGetEntityDefinitionAsync(id)).IsSuccess.ShouldBeTrue();
    }

    private async Task<Guid> CreateNamedAsync(string prefix, Guid? basedOn = null)
    {
        var request = NewCreateDto(displayName: $"{prefix} {Guid.CreateVersion7():N}", extendsEntityId: basedOn);
        var created = await _client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value.Id;
    }

    private async Task CleanUpAndDeleteAsync(Guid basis, Guid derived, string relationship)
    {
        (await _client.SafeDeleteEntityDefinitionAsync(derived)).IsSuccess.ShouldBeTrue();
        (await _client.SafeRemoveEntityReferenceAsync(basis, relationship)).IsSuccess.ShouldBeTrue();
        (await _client.SafeDeleteEntityDefinitionAsync(basis)).IsSuccess.ShouldBeTrue();
    }

    private static (int Total, JsonElement[] Items) Blockers(ResultBase result)
    {
        var error = result.Errors.OfType<ApiError>().Single();
        var blockers = (JsonElement)error.Extensions!["blockers"];
        return (blockers.GetProperty("total").GetInt32(), blockers.GetProperty("items").EnumerateArray().ToArray());
    }

    private static void AssertRelationshipItem(JsonElement item, EntityReferenceDto side)
    {
        AssertItem(item, side.Id, "relationship");
        item.GetProperty("name").GetString().ShouldBe(side.Name);
        item.GetProperty("relatedId").GetGuid().ShouldBe(side.RelatedEntityDefinitionId);
    }

    private static void AssertItem(JsonElement item, Guid id, string kind)
    {
        item.GetProperty("id").GetGuid().ShouldBe(id);
        item.GetProperty("kind").GetString().ShouldBe(kind);
    }
}