using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>
/// Checks the raw JSON, because a JavaScript client loses precision on a 64-bit ETag sent as a number.
/// </summary>
[TestFixture]
public class EntityDefinitionETagJsonTests
{
    private const string Route = "/blueprints/entity-definitions";
    private const string ETagProperty = "eTag";

    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        var tenantId = $"etag-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"etag-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);

        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Add(TenantConstants.HeaderName, tenantId);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task Get_ShouldReturnETagAsString_WhenEntityExists()
    {
        // Arrange
        var created = await CreateAsync();

        // Act
        var fetched = await GetAsync(created);

        // Assert
        created[ETagProperty]!.GetValueKind().ShouldBe(JsonValueKind.String);
        fetched[ETagProperty]!.GetValueKind().ShouldBe(JsonValueKind.String);
        ReadETag(fetched).ShouldBe(ReadETag(created));
    }

    [Test]
    public async Task Update_ShouldRoundTrip_WhenETagSentBackAsReceived()
    {
        // Arrange
        var created = await CreateAsync();

        // Act
        using var response = await UpdateAsync(created, created[ETagProperty]!.DeepClone());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await ReadAsync(response);
        updated[ETagProperty]!.GetValueKind().ShouldBe(JsonValueKind.String);
        ReadETag(updated).ShouldNotBe(ReadETag(created));
    }

    [Test]
    public async Task Update_ShouldReturn200_WhenETagSentAsNumber()
    {
        // Arrange: clients built before the ETag became a string still send a number.
        var created = await CreateAsync();

        // Act
        using var response = await UpdateAsync(created, JsonValue.Create(ReadETag(created)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static long ReadETag(JsonNode entity) =>
        long.Parse(entity[ETagProperty]!.ToString(), CultureInfo.InvariantCulture);

    private static async Task<JsonNode> ReadAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonNode>())!;

    private async Task<JsonNode> CreateAsync()
    {
        using var response = await _client.PostAsJsonAsync(Route, NewCreateDto());
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await ReadAsync(response);
    }

    private async Task<JsonNode> GetAsync(JsonNode entity) =>
        (await _client.GetFromJsonAsync<JsonNode>($"{Route}/{entity["id"]}"))!;

    private Task<HttpResponseMessage> UpdateAsync(JsonNode entity, JsonNode eTag)
    {
        var body = new JsonObject
        {
            [ETagProperty] = eTag,
            ["displayName"] = $"Updated {Guid.CreateVersion7():N}"
        };

        return _client.PutAsJsonAsync($"{Route}/{entity["id"]}", body);
    }
}