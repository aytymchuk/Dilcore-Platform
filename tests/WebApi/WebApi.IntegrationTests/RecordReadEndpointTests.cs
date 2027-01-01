using System.Net;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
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
    public async Task Get_AfterTheEntityChanged_ShouldShowAnAddedFieldAsNull_AndHideARemovedOne()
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
        record["added"]!.Type.ShouldBe(JTokenType.Null);
        record.ContainsKey("old").ShouldBeFalse();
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

    private static string Text(JObject record) => record.ToString(Formatting.None);

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(HttpClient client, string entity, Guid id)
    {
        using var response = await client.GetAsync(new Uri($"/data/{entity}/{id}", UriKind.Relative));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    // So that the next read comes from the database.
    private Task DropActivationsAsync() =>
        _factory.Services.GetRequiredService<IGrainFactory>()
            .GetGrain<IManagementGrain>(0)
            .ForceActivationCollection(TimeSpan.Zero);

    private async Task<EntityDefinitionDto> CreateNamedAsync(string workspace, string name)
    {
        using var blueprints = _factory.CreateTypedClient<WebApi.Client.Clients.IBlueprintsClient>(workspace);
        var created = await blueprints.Client.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: name));
        created.IsSuccess.ShouldBeTrue();
        return created.Value;
    }

    private async Task ReplaceFieldsAsync(EntityDefinitionDto entity, List<FieldDefinitionDto> fields)
    {
        var request = new UpdateEntityDefinitionDto { ETag = entity.ETag, Fields = fields };
        var updated = await _blueprints.Client.SafeUpdateEntityDefinitionAsync(entity.Id, request);
        updated.IsSuccess.ShouldBeTrue();
    }
}