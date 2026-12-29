using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.Infrastructure.BaseIntegrationTest;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>PUT /tenants/current: the name and description of the current workspace.</summary>
[TestFixture]
public class TenantUpdateEndpointTests
{
    private const string Current = "/tenants/current";

    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private string _workspace = null!;
    private string _owner = null!;

    [OneTimeSetUp]
    public void SetUpFactory()
    {
        _factory = new CustomWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [SetUp]
    public async Task SetUpWorkspaceAsync()
    {
        var suffix = Guid.CreateVersion7().ToString("N");
        _workspace = $"update-tenant-{suffix}";
        _owner = $"update-owner-{suffix}";
        await SeedTenantAsync(_factory, _workspace);
        await SeedOwnerAsync(_factory, _owner, _workspace);
    }

    [OneTimeTearDown]
    public async Task TearDownFactoryAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task Update_ByOwner_ChangesNameAndDescription()
    {
        // Arrange
        var before = await GetAsync(_owner, _workspace);

        // Act
        var answer = await PutAsync(_owner, _workspace, "Olive & Oak Kitchen", "Orders", ETagOf(before));

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.OK);
        AssertUpdated(await GetAsync(_owner, _workspace), before);
    }

    [Test]
    public async Task Update_ShowsTheNewNameInTheWorkspaceList()
    {
        // Arrange
        var eTag = ETagOf(await GetAsync(_owner, _workspace));

        // Act
        await PutAsync(_owner, _workspace, "Olive & Oak Kitchen", "Orders", eTag);

        // Assert
        var list = await SendAsync(_owner, HttpMethod.Get, "/tenants", null, null);
        list.Body.EnumerateArray().Single().GetProperty("name").GetString().ShouldBe("Olive & Oak Kitchen");
    }

    [Test]
    public async Task Update_ByMember_IsForbidden()
    {
        // Arrange
        var member = $"update-member-{Guid.CreateVersion7():N}";
        await SeedMemberAsync(_factory, member, _workspace, "Member");

        // Act
        var answer = await PutAsync(member, _workspace, "Taken over", null, "1");

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.Forbidden);
        answer.Body.GetProperty("errorCode").GetString().ShouldBe("FORBIDDEN");
    }

    [Test]
    public async Task Update_OfAnotherWorkspace_IsForbiddenAndChangesNothing()
    {
        // Arrange
        var outsider = $"update-outsider-{Guid.CreateVersion7():N}";
        var other = $"update-other-{Guid.CreateVersion7():N}";
        await SeedTenantAsync(_factory, other);
        await SeedOwnerAsync(_factory, outsider, other);
        var before = await GetAsync(_owner, _workspace);

        // Act
        var answer = await PutAsync(outsider, _workspace, "Taken over", null, ETagOf(before));

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.Forbidden);
        (await GetAsync(_owner, _workspace)).GetRawText().ShouldBe(before.GetRawText());
    }

    [TestCase("")]
    [TestCase("!!!")]
    public async Task Update_WithInvalidName_IsBadRequest(string name)
    {
        // Arrange
        var eTag = ETagOf(await GetAsync(_owner, _workspace));

        // Act
        var answer = await PutAsync(_owner, _workspace, name, null, eTag);

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Update_WithOutdatedETag_IsConflictAndKeepsTheFirstChange()
    {
        // Arrange
        var eTag = ETagOf(await GetAsync(_owner, _workspace));
        await PutAsync(_owner, _workspace, "First change", null, eTag);

        // Act
        var answer = await PutAsync(_owner, _workspace, "Second change", null, eTag);

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.Conflict);
        (await GetAsync(_owner, _workspace)).GetProperty("name").GetString().ShouldBe("First change");
    }

    private void AssertUpdated(JsonElement after, JsonElement before)
    {
        after.GetProperty("name").GetString().ShouldBe("Olive & Oak Kitchen");
        after.GetProperty("description").GetString().ShouldBe("Orders");
        after.GetProperty("systemName").GetString().ShouldBe(_workspace);
        ETagOf(after).ShouldNotBe(ETagOf(before));
    }

    // Sent as text, because a browser cannot hold every 64-bit number.
    private static string ETagOf(JsonElement tenant) => tenant.GetProperty("eTag").GetString()!;

    private async Task<JsonElement> GetAsync(string userId, string workspace) =>
        (await SendAsync(userId, HttpMethod.Get, Current, workspace, null)).Body;

    private Task<(HttpStatusCode Status, JsonElement Body)> PutAsync(
        string userId,
        string workspace,
        string name,
        string? description,
        string eTag) =>
        SendAsync(userId, HttpMethod.Put, Current, workspace, new { name, description, eTag });

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(
        string userId,
        HttpMethod method,
        string path,
        string? workspace,
        object? body)
    {
        _factory.FakeUser.UserId = userId;
        using var request = CreateRequest(method, path, workspace, body);
        using var response = await _client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();

        return (response.StatusCode, JsonElement.Parse(text));
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string path, string? workspace, object? body)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (workspace is not null)
        {
            request.Headers.Add(TenantConstants.HeaderName, workspace);
        }

        return request;
    }
}