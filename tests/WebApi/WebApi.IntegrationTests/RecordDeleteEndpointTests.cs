using System.Net;
using System.Text;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Newtonsoft.Json.Linq;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

[TestFixture]
public class RecordDeleteEndpointTests : RecordEndpointTestBase
{
    [Test]
    public async Task Delete_ShouldReturn204_AndTheRecordIsGone()
    {
        // Arrange
        var (entity, id, eTag) = await CreateRecordAsync();

        // Act
        var deleted = await DeleteAsync(_http, entity.SchemaName, id, $"?eTag={eTag}");
        await DropActivationsAsync();

        // Assert
        deleted.ShouldBe(HttpStatusCode.NoContent);
        (await GetAsync(_http, entity.SchemaName, id)).Status.ShouldBe(HttpStatusCode.NotFound);
        (await PatchStatusAsync(entity.SchemaName, id)).ShouldBe(HttpStatusCode.NotFound);
        (await DeleteAsync(_http, entity.SchemaName, id, $"?eTag={eTag}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [TestCase("", HttpStatusCode.BadRequest)]
    [TestCase("?eTag=", HttpStatusCode.BadRequest)]
    [TestCase("?eTag=one", HttpStatusCode.BadRequest)]
    [TestCase("?eTag=2", HttpStatusCode.Conflict)]
    public async Task Delete_WithoutTheCurrentETag_ShouldKeepTheRecord(string query, HttpStatusCode expected)
    {
        // Arrange
        var (entity, id, _) = await CreateRecordAsync();

        // Act
        var status = await DeleteAsync(_http, entity.SchemaName, id, query);

        // Assert
        status.ShouldBe(expected);
        (await GetAsync(_http, entity.SchemaName, id)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Delete_ShouldFreeTheId_AlsoForAnotherEntity()
    {
        // Arrange
        var (entity, id, eTag) = await CreateRecordAsync();
        var other = await CreateEntityAsync();
        var again = await CreateEntityAsync();
        var body = $$"""{"id":"{{id}}"}""";
        await DeleteAsync(_http, entity.SchemaName, id, $"?eTag={eTag}");

        // Act
        var elsewhere = await PostAsync(_http, other.SchemaName, body);
        await DeleteAsync(_http, other.SchemaName, id, $"?eTag={elsewhere.Record["eTag"]}");
        var third = await PostAsync(_http, again.SchemaName, body);

        // Assert
        elsewhere.Status.ShouldBe(HttpStatusCode.Created);
        third.Status.ShouldBe(HttpStatusCode.Created);
    }

    [Test]
    public async Task Delete_ARecordThatAnotherPointsTo_ShouldLeaveTheOtherUnchanged()
    {
        // Arrange
        var (target, id, eTag) = await CreateRecordAsync();
        var source = await CreateEntityAsync(fields: [Field("Owner", "Identifier", "owner")]);
        var pointing = await _data.Client.SafeCreateRecordAsync(source.SchemaName, new JObject { ["owner"] = id });
        var pointingId = Guid.Parse(pointing.Value["id"]!.Value<string>()!);

        // Act
        var status = await DeleteAsync(_http, target.SchemaName, id, $"?eTag={eTag}");

        // Assert
        status.ShouldBe(HttpStatusCode.NoContent);
        var kept = await _data.Client.SafeGetRecordAsync(source.SchemaName, pointingId);
        kept.Value["owner"]!.Value<string>().ShouldBe(id.ToString("D"));
        kept.Value["eTag"]!.Value<string>().ShouldBe(pointing.Value["eTag"]!.Value<string>());
    }

    [Test]
    public async Task Delete_TheLastRecord_ShouldLetTheEntityDefinitionBeDeleted()
    {
        // Arrange
        var (entity, id, eTag) = await CreateRecordAsync();

        // Act
        var deleted = await _data.Client.SafeDeleteRecordAsync(entity.SchemaName, id, eTag);

        // Assert
        deleted.IsSuccess.ShouldBeTrue();
        (await _blueprints.Client.SafeDeleteEntityDefinitionAsync(entity.Id)).IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task Delete_WithTheETagOfTheRecordThatHadTheIdBefore_ShouldReturn409()
    {
        // Arrange
        var (entity, id, before) = await CreateRecordAsync();
        await DeleteAsync(_http, entity.SchemaName, id, $"?eTag={before}");
        await PostAsync(_http, entity.SchemaName, $$"""{"id":"{{id}}"}""");

        // Act
        var status = await DeleteAsync(_http, entity.SchemaName, id, $"?eTag={before}");

        // Assert
        status.ShouldBe(HttpStatusCode.Conflict);
        (await GetAsync(_http, entity.SchemaName, id)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Delete_ShouldReturn404_ForAnUnknownRecordAndAnUnknownEntity()
    {
        // Arrange
        var (entity, id, _) = await CreateRecordAsync();

        // Act
        var unknownRecord = await DeleteAsync(_http, entity.SchemaName, Guid.CreateVersion7(), "?eTag=1");
        var unknownEntity = await DeleteAsync(_http, "nothing", id, "?eTag=1");

        // Assert
        unknownRecord.ShouldBe(HttpStatusCode.NotFound);
        unknownEntity.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Delete_OfAnEntityMadeAbstract_ShouldReturn400()
    {
        // Arrange
        var (entity, id, _) = await CreateRecordAsync();
        var request = new UpdateEntityDefinitionDto { ETag = entity.ETag, IsAbstract = true };
        (await _blueprints.Client.SafeUpdateEntityDefinitionAsync(entity.Id, request)).IsSuccess.ShouldBeTrue();

        // Act
        var status = await DeleteAsync(_http, entity.SchemaName, id, "?eTag=1");

        // Assert
        status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Delete_InAnotherWorkspace_ShouldReturn404_AndKeepTheRecord()
    {
        // Arrange
        var name = $"Shared {Guid.CreateVersion7():N}";
        var entity = await CreateNamedAsync(_workspace, name);
        await CreateNamedAsync(_otherWorkspace, name);
        var id = Guid.CreateVersion7();
        (await PostAsync(_http, entity.SchemaName, $$"""{"id":"{{id}}"}""")).Status.ShouldBe(HttpStatusCode.Created);
        using var other = _factory.CreateTenantHttpClient(_otherWorkspace);

        // Act
        var status = await DeleteAsync(other, entity.SchemaName, id, "?eTag=1");

        // Assert
        status.ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(_http, entity.SchemaName, id)).Status.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Delete_WithoutTheDataWritePermission_ShouldReturn403()
    {
        // Arrange
        var member = $"rec-auditor-{Guid.CreateVersion7():N}";
        await BaseIntegrationTest.SeedMemberAsync(_factory, member, _workspace, "auditor");
        var owner = _factory.FakeUser.UserId;
        _factory.FakeUser.UserId = member;

        // Act
        var status = await DeleteAsync(_http, "anything", Guid.CreateVersion7(), "?eTag=1");

        // Assert
        _factory.FakeUser.UserId = owner;
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<(EntityDefinitionDto Entity, Guid Id, string ETag)> CreateRecordAsync()
    {
        var entity = await CreateEntityAsync();
        var created = await _data.Client.SafeCreateRecordAsync(entity.SchemaName, new JObject { ["name"] = "Acme" });
        created.IsSuccess.ShouldBeTrue();
        var record = created.Value;
        return (entity, Guid.Parse(record["id"]!.Value<string>()!), record["eTag"]!.Value<string>()!);
    }

    private async Task<HttpStatusCode> PatchStatusAsync(string entity, Guid id)
    {
        using var content = new StringContent("""{"eTag":"1"}""", Encoding.UTF8, "application/json");
        using var response = await _http.PatchAsync(new Uri($"/data/{entity}/{id}", UriKind.Relative), content);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode> DeleteAsync(HttpClient client, string entity, Guid id, string query)
    {
        using var response = await client.DeleteAsync(new Uri($"/data/{entity}/{id}{query}", UriKind.Relative));
        return response.StatusCode;
    }
}