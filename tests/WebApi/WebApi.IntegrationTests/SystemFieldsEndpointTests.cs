using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointAssertions;
using static Dilcore.WebApi.IntegrationTests.EntityDefinitionEndpointDtos;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>Read-only system fields on entity definitions and nested reserved name rejection.</summary>
[TestFixture]
public class SystemFieldsEndpointTests
{
    private const string BaseRoute = "/blueprints/entity-definitions";

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static readonly string[] ExpectedSystemFields =
    [
        "id:Id:Identifier",
        "eTag:ETag:String",
        "createdAt:Created At:DateTime",
        "updatedAt:Updated At:DateTime"
    ];

    private CustomWebApplicationFactory _factory = null!;
    private IBlueprintsClient _client = null!;
    private IDisposable _disposableClient = null!;
    private HttpClient _http = null!;
    private string _tenantId = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _tenantId = $"sysfields-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.UserId = $"sysfields-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = _tenantId;
        await BaseIntegrationTest.SeedUserAndTenantAsync(_factory, _factory.FakeUser);
    }

    [SetUp]
    public void SetUp()
    {
        var typedClient = _factory.CreateTypedClient<IBlueprintsClient>(_tenantId);
        _disposableClient = typedClient;
        _client = typedClient.Client;
        _http = _factory.CreateClient();
        _http.DefaultRequestHeaders.Add(TenantConstants.HeaderName, _tenantId);
    }

    [TearDown]
    public void TearDown()
    {
        _http.Dispose();
        _disposableClient.Dispose();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync() => await _factory.DisposeAsync();

    [Test]
    public async Task EntityDefinitionResponses_ShouldIncludeReadOnlySystemFields()
    {
        // Arrange
        var created = await _client.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: UniqueName("Item")));
        created.IsSuccess.ShouldBeTrue();

        // Act
        var fetched = await _client.SafeGetEntityDefinitionAsync(created.Value.Id);
        var updated = await _client.SafeUpdateEntityDefinitionAsync(
            created.Value.Id, Update(created.Value.ETag, displayName: UniqueName("Item Updated")));
        var listed = await _client.SafeGetEntityDefinitionsAsync();

        // Assert
        AssertSystemFields(created.Value);
        AssertSystemFields(fetched.Value);
        AssertSystemFields(updated.Value);
        AssertSystemFields(listed.Value.Items.Single(x => x.Id == created.Value.Id));
    }

    [Test]
    public async Task CreateAndUpdate_WithCustomSystemFieldsInPayload_ShouldIgnoreThem()
    {
        // Arrange
        var createPayload = new { displayName = UniqueName("Locked"), systemFields = Array.Empty<object>() };

        // Act
        var created = await ReadDtoAsync(await _http.PostAsJsonAsync(BaseRoute, createPayload), HttpStatusCode.Created);
        var updated = await SendCustomSystemFieldsUpdateAsync(created);

        // Assert
        AssertSystemFields(created);
        AssertSystemFields(updated);
    }

    [TestCase("id")]
    [TestCase("eTag")]
    [TestCase("createdAt")]
    [TestCase("updatedAt")]
    public async Task Create_WithNestedReservedFieldName_ShouldReturn400(string reservedName)
    {
        // Arrange
        var nested = Field("Details", "Object", fields: [Field("Nested", "String", reservedName)]);
        var request = NewCreateDto(displayName: UniqueName("NestedCreate"), fields: [nested]);

        // Act
        var result = await _client.SafeCreateEntityDefinitionAsync(request);

        // Assert
        AssertFailed(result, (int)HttpStatusCode.BadRequest);
    }

    [TestCase("id")]
    [TestCase("eTag")]
    [TestCase("createdAt")]
    [TestCase("updatedAt")]
    public async Task Update_WithNestedReservedFieldName_ShouldReturn400(string reservedName)
    {
        // Arrange
        var created = await _client.SafeCreateEntityDefinitionAsync(NewCreateDto(displayName: UniqueName("NestedUpdate")));
        created.IsSuccess.ShouldBeTrue();
        var nested = Field("Details", "Object", fields: [Field("Nested", "String", reservedName)]);
        var update = Update(created.Value.ETag, fields: [nested]);

        // Act
        var result = await _client.SafeUpdateEntityDefinitionAsync(created.Value.Id, update);

        // Assert
        AssertFailed(result, (int)HttpStatusCode.BadRequest);
    }

    private async Task<EntityDefinitionDto> SendCustomSystemFieldsUpdateAsync(EntityDefinitionDto created)
    {
        var payload = new
        {
            eTag = created.ETag.ToString(CultureInfo.InvariantCulture),
            displayName = UniqueName("Locked Updated"),
            systemFields = new[] { new { schemaName = "fake", displayName = "Fake", type = "String" } }
        };
        var response = await _http.PutAsJsonAsync($"{BaseRoute}/{created.Id}", payload);
        return await ReadDtoAsync(response, HttpStatusCode.OK);
    }

    private static string UniqueName(string prefix) => $"{prefix} {Guid.CreateVersion7():N}";

    private static void AssertSystemFields(EntityDefinitionDto dto) =>
        dto.SystemFields.Select(Describe).ShouldBe(ExpectedSystemFields);

    private static string Describe(FieldDefinitionDto field) =>
        $"{field.SchemaName}:{field.DisplayName}:{field.Type}";

    private static async Task<EntityDefinitionDto> ReadDtoAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        response.StatusCode.ShouldBe(expected);
        var json = await response.Content.ReadAsStringAsync();
        var dto = JsonSerializer.Deserialize<EntityDefinitionDto>(json, WebJson);
        return dto.ShouldNotBeNull();
    }
}