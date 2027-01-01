using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json.Linq;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RecordCreationEndpointTests : RecordEndpointTestBase
{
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
        ShouldBeTheTimeOfCreation(record);
        record["createdAt"]!.GetValue<string>().ShouldBe(record["updatedAt"]!.GetValue<string>());
        record["total"]!.ToJsonString().ShouldBe("5");
        record["since"]!.GetValue<string>().ShouldBe("2026-05-01T10:00:00Z");
        record.ContainsKey("note").ShouldBeFalse();
    }

    [Test]
    public async Task Create_ShouldLeaveOutAFieldNotSent_AndReturnNullForOneSentAsNull()
    {
        // Arrange
        var entity = await CreateEntityAsync(fields: EveryFieldType());
        const string body = """{"text":null,"address":{},"lines":[{"amount":null},{}]}""";

        // Act
        var (status, _, record) = await PostAsync(_http, entity.SchemaName, body);

        // Assert
        status.ShouldBe(HttpStatusCode.Created);
        record.Select(NameOf).ShouldBe(["id", "eTag", "createdAt", "updatedAt", "text", "address", "lines"]);
        record["text"].ShouldBeNull();
        record["address"]!.ToJsonString().ShouldBe("{}");
        record["lines"]!.ToJsonString().ShouldBe("""[{"amount":null},{}]""");
    }

    [Test]
    public async Task Create_ShouldStoreEveryFieldTypeFlat_InTheWorkspaceDatabaseOnly()
    {
        // Arrange
        var entity = await CreateEntityAsync(fields: EveryFieldType());
        var id = Guid.CreateVersion7();
        var record = EveryValue(id);

        // Act
        var created = await _data.Client.SafeCreateRecordAsync(entity.SchemaName, record);

        // Assert
        created.IsSuccess.ShouldBeTrue();
        var stored = await StoredAsync(_workspace, entity.SchemaName);
        AssertSystemFields(stored, id);
        AssertFieldTypes(stored);
        var elsewhere = await RecordsAsync(_otherWorkspace, entity.SchemaName);
        (await elsewhere.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty)).ShouldBe(0);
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
    public async Task Create_ShouldReturn409_WhenARecordOfAnotherEntityHasTheId()
    {
        // Arrange
        var first = await CreateEntityAsync();
        var second = await CreateEntityAsync();
        var body = $$"""{"id":"{{Guid.CreateVersion7()}}"}""";
        (await PostAsync(_http, first.SchemaName, body)).Status.ShouldBe(HttpStatusCode.Created);

        // Act
        var (status, _, _) = await PostAsync(_http, second.SchemaName, body);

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
        using var other = _factory.CreateTenantHttpClient(_otherWorkspace);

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
        var storage = await TenantDatabases.StorageIdentifierAsync(_factory, _workspace);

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

    private static void AssertSystemFields(BsonDocument stored, Guid id)
    {
        stored["_id"].AsBsonBinaryData.ToGuid(GuidRepresentation.Standard).ShouldBe(id);
        stored.Contains("id").ShouldBeFalse();
        stored.Contains("data").ShouldBeFalse();
        stored["eTag"].BsonType.ShouldBe(BsonType.Int64);
        stored["createdAt"].BsonType.ShouldBe(BsonType.DateTime);
        stored["updatedAt"].BsonType.ShouldBe(BsonType.DateTime);
    }

    private static void AssertFieldTypes(BsonDocument stored)
    {
        stored["text"].BsonType.ShouldBe(BsonType.String);
        stored["flag"].BsonType.ShouldBe(BsonType.Boolean);
        stored["total"].BsonType.ShouldBe(BsonType.Decimal128);
        stored["since"].ToUniversalTime().ShouldBe(new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc));
        stored["owner"].AsBsonBinaryData.SubType.ShouldBe(BsonBinarySubType.UuidStandard);
        stored["address"]["moved"].BsonType.ShouldBe(BsonType.DateTime);
        stored["lines"][0]["amount"].BsonType.ShouldBe(BsonType.Decimal128);
    }

    private static string NameOf(KeyValuePair<string, JsonNode?> property) => property.Key;

    private static string FieldPathOf(KeyValuePair<string, JsonNode?> error) => error.Key;

    private async Task<IMongoCollection<BsonDocument>> RecordsAsync(string workspace, string entity)
    {
        var database = await TenantDatabases.OpenAsync(_factory, workspace, "data");
        return database.GetCollection<BsonDocument>(entity);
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

    private static void ShouldBeTheTimeOfCreation(JsonObject record)
    {
        var createdAt = DateTimeOffset.Parse(record["createdAt"]!.GetValue<string>(), CultureInfo.InvariantCulture);
        record["eTag"]!.GetValue<string>().ShouldBe(createdAt.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
    }
}