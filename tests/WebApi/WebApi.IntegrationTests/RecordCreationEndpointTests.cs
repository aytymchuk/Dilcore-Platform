using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Tenancy.Actors.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RecordCreationEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IDisposableClient<IBlueprintsClient> _blueprints = null!;
    private IDisposableClient<IDataClient> _data = null!;
    private HttpClient _http = null!;
    private string _workspace = null!;
    private string _otherWorkspace = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _factory.FakeUser.UserId = $"rec-user-{Guid.CreateVersion7():N}";
        _workspace = await SeedWorkspaceAsync("rec-tenant");
        _otherWorkspace = await SeedWorkspaceAsync("rec-other");
        _blueprints = _factory.CreateTypedClient<IBlueprintsClient>(_workspace);
        _data = _factory.CreateTypedClient<IDataClient>(_workspace);
        _http = CreateHttpClient(_workspace);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        _blueprints.Dispose();
        _data.Dispose();
        _http.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task Create_ShouldReturn201WithTheRecordAndItsLocation()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        const string body = """{"name":"Acme","total":5,"since":"2026-05-01T12:00:00+02:00","eTag":"9","note":"x"}""";

        // Act
        var (status, location, record) = await PostAsync(_http, entity.SchemaName, body);

        // Assert
        status.ShouldBe(HttpStatusCode.Created);
        var id = record["id"]!.GetValue<string>();
        location.ShouldBe($"/data/{entity.SchemaName}/{id}");
        record["eTag"]!.GetValue<string>().ShouldBe("1");
        record["createdAt"]!.GetValue<string>().ShouldBe(record["updatedAt"]!.GetValue<string>());
        record["total"]!.ToJsonString().ShouldBe("5");
        record["since"]!.GetValue<string>().ShouldBe("2026-05-01T10:00:00Z");
        record.ContainsKey("note").ShouldBeFalse();
    }

    [Test]
    public async Task Create_ShouldStoreTypedValuesInTheWorkspaceDatabase()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        var id = Guid.CreateVersion7();
        var record = new JsonObject { ["id"] = id.ToString(), ["total"] = 1.5m, ["since"] = "2026-05-01T10:00:00Z" };

        // Act
        var created = await _data.Client.SafeCreateRecordAsync(entity.SchemaName, record);

        // Assert
        created.IsSuccess.ShouldBeTrue();
        var stored = await StoredAsync(_workspace, entity.SchemaName);
        stored["_id"].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard).ShouldBe(id);
        stored["data"]["total"].BsonType.ShouldBe(BsonType.Decimal128);
        stored["data"]["since"].BsonType.ShouldBe(BsonType.DateTime);
    }

    [Test]
    public async Task Create_ShouldReturn409_WhenTheIdIsTaken()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        var body = $$"""{"id":"{{Guid.CreateVersion7()}}"}""";
        (await PostAsync(_http, entity.SchemaName, body)).Status.ShouldBe(HttpStatusCode.Created);

        // Act
        var (status, _, _) = await PostAsync(_http, entity.SchemaName, body);

        // Assert
        status.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Create_ShouldReturnEveryInheritedAndOwnError_ByPath()
    {
        // Arrange
        var basis = await CreateEntityAsync();
        var derived = await CreateEntityAsync(extends: basis.Id, fields: [Field("Code", "String", "code")]);

        // Act
        var (status, _, problem) = await PostAsync(_http, derived.SchemaName, """{"total":"5","code":1}""");

        // Assert
        status.ShouldBe(HttpStatusCode.BadRequest);
        var errors = problem["errors"]!.AsObject();
        errors.Select(FieldPathOf).ShouldBe(["code", "total"], ignoreOrder: true);
    }

    [TestCase("[]")]
    [TestCase("")]
    public async Task Create_ShouldReturn400_WhenTheBodyIsNotAnObject(string body)
    {
        // Arrange
        var entity = await CreateEntityAsync();

        // Act
        var (status, _, _) = await PostAsync(_http, entity.SchemaName, body);

        // Assert
        status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Create_ShouldReturn404ForAnUnknownEntity_And400ForAnAbstractOne()
    {
        // Arrange
        var entity = await CreateEntityAsync(isAbstract: true);

        // Act
        var unknown = await PostAsync(_http, "nothingHere", "{}");
        var abstractOne = await PostAsync(_http, entity.SchemaName, "{}");

        // Assert
        unknown.Status.ShouldBe(HttpStatusCode.NotFound);
        abstractOne.Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Create_InAnotherWorkspace_ShouldNotSeeTheEntity()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        using var other = CreateHttpClient(_otherWorkspace);

        // Act
        var (status, _, _) = await PostAsync(other, entity.SchemaName, "{}");

        // Assert
        status.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Create_Responses_ShouldNotShowStorageNames()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        var body = $$"""{"id":"{{Guid.CreateVersion7()}}"}""";
        var storage = (await TenantAsync(_workspace)).StorageIdentifier;

        // Act
        var created = await PostAsync(_http, entity.SchemaName, body);
        var duplicate = await PostAsync(_http, entity.SchemaName, body);

        // Assert
        created.Record.ToJsonString().ShouldNotContain(storage);
        duplicate.Record.ToJsonString().ShouldNotContain(storage);
    }

    [Test]
    public async Task Create_WithoutTheDataWritePermission_ShouldReturn403()
    {
        // Arrange
        var member = $"rec-auditor-{Guid.CreateVersion7():N}";
        await BaseIntegrationTest.SeedMemberAsync(_factory, member, _workspace, "auditor");
        var owner = _factory.FakeUser.UserId;
        _factory.FakeUser.UserId = member;

        // Act
        var (status, _, _) = await PostAsync(_http, "anything", "{}");

        // Assert
        _factory.FakeUser.UserId = owner;
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task DeleteEntity_WithRecords_ShouldListThemAsABlocker()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        (await PostAsync(_http, entity.SchemaName, "{}")).Status.ShouldBe(HttpStatusCode.Created);

        // Act
        using var response = await _http.DeleteAsync(new Uri($"/blueprints/entity-definitions/{entity.Id}", UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        problem["blockers"]!["items"]![0]!["kind"]!.GetValue<string>().ShouldBe("records");
    }

    [Test]
    public async Task DeleteEntity_WithRecordsOnlyInAnotherWorkspace_ShouldSucceed()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        await InsertRecordAsync(_otherWorkspace, entity.SchemaName);

        // Act
        var result = await _blueprints.Client.SafeDeleteEntityDefinitionAsync(entity.Id);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private static string FieldPathOf(KeyValuePair<string, JsonNode?> error) => error.Key;

    private async Task<string> SeedWorkspaceAsync(string prefix)
    {
        var workspace = $"{prefix}-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = workspace;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
        return workspace;
    }

    private HttpClient CreateHttpClient(string workspace)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-tenant", workspace);
        return client;
    }

    private async Task<EntityDefinitionDto> CreateEntityAsync(
        Guid? extends = null,
        bool isAbstract = false,
        List<FieldDefinitionDto>? fields = null)
    {
        var request = NewCreateDto(
            displayName: $"Record {Guid.CreateVersion7():N}",
            fields: fields ?? (extends is null ? DefaultFields() : []),
            isAbstract: isAbstract,
            extendsEntityId: extends);
        var created = await _blueprints.Client.SafeCreateEntityDefinitionAsync(request);
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private static List<FieldDefinitionDto> DefaultFields() =>
    [
        Field("Name", "String", "name"),
        Field("Total", "Number", "total"),
        Field("Since", "DateTime", "since")
    ];

    private static async Task<(HttpStatusCode Status, string? Location, JsonObject Record)> PostAsync(
        HttpClient client, string entity, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(new Uri($"/data/{entity}", UriKind.Relative), content);
        var text = await response.Content.ReadAsStringAsync();
        var json = text.Length == 0 ? new JsonObject() : JsonNode.Parse(text)!.AsObject();
        return (response.StatusCode, response.Headers.Location?.ToString(), json);
    }

    private async Task<TenantDto> TenantAsync(string workspace)
    {
        using var scope = _factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        return (await grainFactory.GetGrain<ITenantGrain>(workspace).GetAsync()).ShouldNotBeNull();
    }

    private async Task<IMongoCollection<BsonDocument>> RecordsAsync(string workspace, string entity)
    {
        var tenant = await TenantAsync(workspace);
        var client = new MongoClient(TestContainerFixture.MongoDbConnectionString);
        return client.GetDatabase($"{tenant.StorageIdentifier}_data").GetCollection<BsonDocument>(entity);
    }

    private async Task<BsonDocument> StoredAsync(string workspace, string entity)
    {
        var records = await RecordsAsync(workspace, entity);
        return await records.Find(FilterDefinition<BsonDocument>.Empty).SingleAsync();
    }

    private async Task InsertRecordAsync(string workspace, string entity)
    {
        var records = await RecordsAsync(workspace, entity);
        await records.InsertOneAsync(new BsonDocument());
    }
}