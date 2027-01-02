using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Extensions;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>Related entities and the calls that the record link tests share.</summary>
public abstract class RecordLinkEndpointTestBase : RecordEndpointTestBase
{
    // A ManyToOne link is stored on the source, a OneToMany one on the target.
    protected async Task<RelatedEntities> RelateAsync(string type)
    {
        var source = await CreateEntityAsync();
        var target = await CreateEntityAsync();
        var added = await _blueprints.Client.SafeAddEntityReferenceAsync(source.Id, Reference(target.Id, type));
        added.IsSuccess.ShouldBeTrue();

        return new RelatedEntities(
            source.SchemaName, target.SchemaName, target.Id, await SideNameAsync(source.Id), await SideNameAsync(target.Id));
    }

    protected async Task<RelatedEntities> RelateToItselfAsync()
    {
        var entity = await CreateEntityAsync();
        var added = await _blueprints.Client.SafeAddEntityReferenceAsync(entity.Id, Reference(entity.Id, "ManyToOne"));
        added.IsSuccess.ShouldBeTrue();
        var sides = (await _blueprints.Client.SafeGetEntityDefinitionAsync(entity.Id)).Value.References;
        var forward = sides.Single(side => side.ReferenceType == "ManyToOne").SchemaName;
        var reverse = sides.Single(side => side.ReferenceType == "OneToMany").SchemaName;

        return new RelatedEntities(entity.SchemaName, entity.SchemaName, entity.Id, forward, reverse);
    }

    private async Task<string> SideNameAsync(Guid entityId)
    {
        var entity = await _blueprints.Client.SafeGetEntityDefinitionAsync(entityId);
        return entity.Value.References.Single().SchemaName;
    }

    protected async Task<Guid> NewRecordAsync(string entity, JsonObject? body = null)
    {
        var (status, record) = await PostRecordAsync(entity, body ?? []);
        status.ShouldBe(HttpStatusCode.Created, record.ToJsonString());
        return Guid.Parse(record["id"]!.GetValue<string>());
    }

    protected async Task<(HttpStatusCode Status, JsonObject Body)> PostRecordAsync(string entity, JsonObject body)
    {
        var (status, _, record) = await PostAsync(_http, entity, body.ToJsonString());
        return (status, record);
    }

    protected async Task<(HttpStatusCode Status, JsonObject Body)> ChangeAsync(string entity, Guid id, JsonObject changes)
    {
        var sent = (JsonObject)changes.DeepClone();
        sent["eTag"] = (await ReadAsync(entity, id))["eTag"]!.GetValue<string>();
        using var content = new StringContent(sent.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await _http.PatchAsync(new Uri($"/data/{entity}/{id}", UriKind.Relative), content);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, JsonNode.Parse(text)!.AsObject());
    }

    protected async Task<JsonObject> ReadAsync(string entity, Guid id)
    {
        var (status, body) = await GetAsync(_http, entity, id);
        status.ShouldBe(HttpStatusCode.OK, body);
        return JsonNode.Parse(body)!.AsObject();
    }

    protected async Task<string> ValueAsync(string entity, Guid id, string name)
    {
        var record = await ReadAsync(entity, id);
        record.ContainsKey(name).ShouldBeTrue(record.ToJsonString());
        return record[name]?.ToJsonString() ?? "null";
    }

    protected static JsonObject Link(string name, Guid? id) => new() { [name] = id?.ToString() };

    protected static JsonObject Links(string name, params Guid[] ids) => new() { [name] = Array(ids) };

    protected static JsonArray Array(params Guid[] ids) =>
        new(ids.Select(ToJson).ToArray());

    private static JsonNode? ToJson(Guid id) => JsonValue.Create(id.ToString());

    protected static string Quoted(Guid id) => $"\"{id}\"";

    protected static string Listed(params Guid[] ids) => Array(ids.Order().ToArray()).ToJsonString();
}