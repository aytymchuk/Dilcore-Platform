using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.Infrastructure.BaseIntegrationTest;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>What each role may do with a workspace's entity definitions.</summary>
[TestFixture]
public class PermissionEnforcementTests
{
    private const string Definitions = "/blueprints/entity-definitions";

    private static readonly string Suffix = Guid.CreateVersion7().ToString("N");
    private static readonly string Workspace = $"permission-tenant-{Suffix}";
    private static readonly string OtherWorkspace = $"permission-other-{Suffix}";
    private static readonly string Owner = $"permission-owner-{Suffix}";
    private static readonly string Member = $"permission-member-{Suffix}";
    private static readonly string Unknown = $"permission-unknown-{Suffix}";
    private static readonly string Outsider = $"permission-outsider-{Suffix}";

    private static readonly object[] Writes =
    [
        new object[] { "POST", Definitions },
        new object[] { "PUT", $"{Definitions}/{Guid.Empty}" },
        new object[] { "DELETE", $"{Definitions}/{Guid.Empty}" },
        new object[] { "POST", $"{Definitions}/{Guid.Empty}/references" },
        new object[] { "DELETE", $"{Definitions}/{Guid.Empty}/references/name" }
    ];

    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _client = _factory.CreateClient();
        await SeedWorkspacesAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [TestCaseSource(nameof(Writes))]
    public async Task Write_ByOwner_IsAllowed(string method, string path)
    {
        // Act
        var answer = await SendAsync(Owner, method, path, Workspace);

        // Assert
        answer.Status.ShouldNotBe(HttpStatusCode.Forbidden);
    }

    [TestCaseSource(nameof(Writes))]
    public async Task Write_ByMember_IsForbidden(string method, string path)
    {
        // Act
        var answer = await SendAsync(Member, method, path, Workspace);

        // Assert
        AssertForbidden(answer);
    }

    [TestCaseSource(nameof(Writes))]
    public async Task Write_ByUnknownRole_IsForbidden(string method, string path)
    {
        // Act
        var answer = await SendAsync(Unknown, method, path, Workspace);

        // Assert
        AssertForbidden(answer);
    }

    [TestCaseSource(nameof(Writes))]
    public async Task Write_ByAnOwnerOfAnotherWorkspace_IsForbidden(string method, string path)
    {
        // Act
        var answer = await SendAsync(Outsider, method, path, Workspace);

        // Assert
        AssertForbidden(answer);
    }

    [TestCaseSource(nameof(Writes))]
    public async Task Write_WithoutWorkspace_IsForbidden(string method, string path)
    {
        // Act
        var answer = await SendAsync(Owner, method, path, null);

        // Assert
        AssertForbidden(answer);
    }

    [TestCase("member")]
    [TestCase("unknown")]
    public async Task List_WithoutManagePermission_IsAllowed(string role)
    {
        // Arrange
        var userId = role == "member" ? Member : Unknown;

        // Act
        var answer = await SendAsync(userId, "GET", Definitions, Workspace);

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.OK);
    }

    private async Task SeedWorkspacesAsync()
    {
        await SeedTenantAsync(_factory, Workspace);
        await SeedTenantAsync(_factory, OtherWorkspace);
        await SeedOwnerAsync(_factory, Owner, Workspace);
        await SeedMemberAsync(_factory, Member, Workspace, "Member");
        await SeedMemberAsync(_factory, Unknown, Workspace, "Auditor");
        await SeedOwnerAsync(_factory, Outsider, OtherWorkspace);
    }

    private async Task<(HttpStatusCode Status, string Body)> SendAsync(
        string userId,
        string method,
        string path,
        string? tenant)
    {
        _factory.FakeUser.UserId = userId;
        using var request = CreateRequest(method, path, tenant);
        using var response = await _client.SendAsync(request);

        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static HttpRequestMessage CreateRequest(string method, string path, string? tenant)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };
        if (tenant is not null)
        {
            request.Headers.Add(TenantConstants.HeaderName, tenant);
        }

        return request;
    }

    private static void AssertForbidden((HttpStatusCode Status, string Body) answer)
    {
        answer.Status.ShouldBe(HttpStatusCode.Forbidden);
        JsonElement.Parse(answer.Body).GetProperty("errorCode").GetString().ShouldBe("FORBIDDEN");
    }
}