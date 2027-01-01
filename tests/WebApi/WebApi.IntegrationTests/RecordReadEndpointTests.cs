using System.Net;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Newtonsoft.Json.Linq;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RecordReadEndpointTests : RecordEndpointTestBase
{
    [Test]
    public async Task Get_ShouldReturnWhatCreateDid_FromGrainStateAndFromTheDatabase()
    {
        // Arrange
        var entity = await CreateEntityAsync(fields: EveryFieldType());
        var derived = await CreateEntityAsync(extends: entity.Id, fields: [Field("Born", "DateTime", "born")]);
        var id = Guid.CreateVersion7();
        var values = EveryValue(id);
        values["born"] = "1900-02-03T04:05:06.007Z";
        var created = await _data.Client.SafeCreateRecordAsync(derived.SchemaName, values);
        created.IsSuccess.ShouldBeTrue();

        // Act
        var held = await _data.Client.SafeGetRecordAsync(derived.SchemaName, id);
        await DropActivationsAsync();
        var read = await _data.Client.SafeGetRecordAsync(derived.SchemaName, id);

        // Assert
        Text(held.Value).ShouldBe(Text(created.Value));
        Text(read.Value).ShouldBe(Text(created.Value));
    }

    [TestCase("""{"total":1.50,"address":{"moved":null},"lines":[{"amount":null},{}]}""")]
    [TestCase("""{"text":null,"flag":null,"total":null,"since":null,"owner":null,"address":null,"lines":null}""")]
    [TestCase("""{"address":{},"lines":[]}""")]
    public async Task Get_ShouldReturnTheBodyOfCreate_ForAPartialRecord(string body)
    {
        // Arrange
        var entity = await CreateEntityAsync(fields: [.. EveryFieldType(), Field("Scan", "File", "scan")]);
        var (status, _, created) = await PostAsync(_http, entity.SchemaName, body);
        status.ShouldBe(HttpStatusCode.Created);
        var id = Guid.Parse(created["id"]!.GetValue<string>());

        // Act
        var held = await GetAsync(_http, entity.SchemaName, id);
        await DropActivationsAsync();
        var read = await GetAsync(_http, entity.SchemaName, id);

        // Assert
        JsonNode.DeepEquals(JsonNode.Parse(held.Body), created).ShouldBeTrue(held.Body);
        read.Body.ShouldBe(held.Body);
    }

    [Test]
    public async Task Get_ShouldReturn404_ForAnUnknownRecordAndAnUnknownEntity()
    {
        // Arrange
        var entity = await CreateEntityAsync();
        var id = Guid.CreateVersion7();

        // Act
        var unknownRecord = await GetAsync(_http, entity.SchemaName, id);
        var unknownEntity = await GetAsync(_http, "nothingHere", id);

        // Assert
        unknownRecord.Status.ShouldBe(HttpStatusCode.NotFound);
        unknownEntity.Status.ShouldBe(HttpStatusCode.NotFound);
        var storage = await TenantDatabases.StorageIdentifierAsync(_factory, _workspace);
        unknownRecord.Body.ShouldNotContain(storage);
    }

    [Test]
    public async Task Get_InAnotherWorkspace_ShouldReturn404_WithTheGrainActiveAndInactive()
    {
        // Arrange
        var name = $"Shared {Guid.CreateVersion7():N}";
        var entity = await CreateNamedAsync(_workspace, name);
        (await CreateNamedAsync(_otherWorkspace, name)).SchemaName.ShouldBe(entity.SchemaName);
        var id = Guid.CreateVersion7();
        (await PostAsync(_http, entity.SchemaName, $$"""{"id":"{{id}}"}""")).Status.ShouldBe(HttpStatusCode.Created);
        using var other = _factory.CreateTenantHttpClient(_otherWorkspace);

        // Act
        var active = await GetAsync(other, entity.SchemaName, id);
        await DropActivationsAsync();
        var inactive = await GetAsync(other, entity.SchemaName, id);

        // Assert
        active.Status.ShouldBe(HttpStatusCode.NotFound);
        inactive.Status.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Get_AfterTheEntityChanged_ShouldReturnTheRecordAsStored()
    {
        // Arrange
        var entity = await CreateEntityAsync(fields: [Field("Old", "String", "old"), Field("Kept", "String", "kept")]);
        var id = Guid.CreateVersion7();
        var body = $$"""{"id":"{{id}}","old":"a","kept":"b"}""";
        (await PostAsync(_http, entity.SchemaName, body)).Status.ShouldBe(HttpStatusCode.Created);
        await ReplaceFieldsAsync(entity, [Field("Kept", "String", "kept"), Field("Added", "String", "added")]);

        // Act
        var result = await _data.Client.SafeGetRecordAsync(entity.SchemaName, id);

        // Assert
        var record = result.Value;
        record["kept"]!.Value<string>().ShouldBe("b");
        record["old"]!.Value<string>().ShouldBe("a");
        record.ContainsKey("added").ShouldBeFalse();
    }

    [Test]
    public async Task Get_WithoutTheDataReadPermission_ShouldReturn403()
    {
        // Arrange
        var member = $"rec-auditor-{Guid.CreateVersion7():N}";
        await BaseIntegrationTest.SeedMemberAsync(_factory, member, _workspace, "auditor");
        var owner = _factory.FakeUser.UserId;
        _factory.FakeUser.UserId = member;

        // Act
        var (status, _) = await GetAsync(_http, "anything", Guid.CreateVersion7());

        // Assert
        _factory.FakeUser.UserId = owner;
        status.ShouldBe(HttpStatusCode.Forbidden);
    }
}