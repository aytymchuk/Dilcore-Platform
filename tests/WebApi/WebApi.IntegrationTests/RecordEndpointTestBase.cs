using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Newtonsoft.Json.Linq;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>Two workspaces and the calls that the record endpoint tests share.</summary>
public abstract class RecordEndpointTestBase
{
    protected CustomWebApplicationFactory _factory = null!;
    protected IDisposableClient<IBlueprintsClient> _blueprints = null!;
    protected IDisposableClient<IDataClient> _data = null!;
    protected HttpClient _http = null!;
    protected string _workspace = null!;
    protected string _otherWorkspace = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _factory.FakeUser.UserId = $"rec-user-{Guid.CreateVersion7():N}";
        _workspace = await SeedWorkspaceAsync("rec-tenant");
        _otherWorkspace = await SeedWorkspaceAsync("rec-other");
        _blueprints = _factory.CreateTypedClient<IBlueprintsClient>(_workspace);
        _data = _factory.CreateTypedClient<IDataClient>(_workspace);
        _http = _factory.CreateTenantHttpClient(_workspace);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        _blueprints.Dispose();
        _data.Dispose();
        _http.Dispose();
        await _factory.DisposeAsync();
    }

    protected static List<FieldDefinitionDto> EveryFieldType() =>
    [
        Field("Text", "String", "text"),
        Field("Flag", "Boolean", "flag"),
        Field("Total", "Number", "total"),
        Field("Since", "DateTime", "since"),
        Field("Owner", "Identifier", "owner"),
        Field("Address", "Object", "address", [Field("Moved", "DateTime", "moved")]),
        Field("Lines", "Array", "lines", [Field("Amount", "Number", "amount")])
    ];

    protected static JObject EveryValue(Guid id) =>
        new()
        {
            ["id"] = id.ToString(),
            ["text"] = "2026-05-01",
            ["flag"] = true,
            ["total"] = 1.5m,
            ["since"] = "2026-05-01T12:00:00+02:00",
            ["owner"] = "0198a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b",
            ["address"] = new JObject { ["moved"] = "2026-01-02T00:00:00Z" },
            ["lines"] = new JArray(new JObject { ["amount"] = 0.1m })
        };

    private async Task<string> SeedWorkspaceAsync(string prefix)
    {
        var workspace = $"{prefix}-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = workspace;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
        return workspace;
    }

    protected async Task<EntityDefinitionDto> CreateEntityAsync(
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

    protected static async Task<(HttpStatusCode Status, string? Location, JsonObject Record)> PostAsync(
        HttpClient client, string entity, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(new Uri($"/data/{entity}", UriKind.Relative), content);
        var text = await response.Content.ReadAsStringAsync();
        var json = text.Length == 0 ? new JsonObject() : JsonNode.Parse(text)!.AsObject();
        return (response.StatusCode, response.Headers.Location?.ToString(), json);
    }
}