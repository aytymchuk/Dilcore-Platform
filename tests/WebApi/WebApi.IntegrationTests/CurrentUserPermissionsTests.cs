using System.Net;
using Dilcore.Authentication.Abstractions;
using Dilcore.Identity.Contracts.Permissions;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Refit;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.Infrastructure.BaseIntegrationTest;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>What <c>GET /users/me/permissions</c> answers for each kind of caller.</summary>
[TestFixture]
public class CurrentUserPermissionsTests
{
    private static readonly string Suffix = Guid.CreateVersion7().ToString("N");
    private static readonly string Workspace = $"rights-tenant-{Suffix}";
    private static readonly string OtherWorkspace = $"rights-other-{Suffix}";
    private static readonly string Owner = $"rights-owner-{Suffix}";
    private static readonly string Member = $"rights-member-{Suffix}";
    private static readonly string Unknown = $"rights-unknown-{Suffix}";
    private static readonly string Outsider = $"rights-outsider-{Suffix}";

    private CustomWebApplicationFactory _factory = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        await SeedTenantAsync(_factory, Workspace);
        await SeedTenantAsync(_factory, OtherWorkspace);
        await SeedOwnerAsync(_factory, Owner, Workspace);
        await SeedMemberAsync(_factory, Member, Workspace, Roles.Member);
        await SeedMemberAsync(_factory, Unknown, Workspace, "Auditor");
        await SeedOwnerAsync(_factory, Outsider, OtherWorkspace);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task GetPermissions_Owner_ReturnsAllOfThemForTheWorkspace()
    {
        // Act
        var answer = await GetPermissionsAsync(Owner, Workspace);

        // Assert
        answer.Tenant.ShouldBe(Workspace);
        answer.Permissions.ShouldBe(RolePermissions.For([Roles.Owner]), ignoreOrder: true);
    }

    [Test]
    public async Task GetPermissions_Member_ReturnsDataPermissionsForTheWorkspace()
    {
        // Act
        var answer = await GetPermissionsAsync(Member, Workspace);

        // Assert
        answer.Tenant.ShouldBe(Workspace);
        answer.Permissions.ShouldBe(RolePermissions.For([Roles.Member]), ignoreOrder: true);
    }

    [Test]
    public async Task GetPermissions_RoleWithoutPermissions_ReturnsNone()
    {
        // Act
        var answer = await GetPermissionsAsync(Unknown, Workspace);

        // Assert
        answer.Tenant.ShouldBe(Workspace);
        answer.Permissions.ShouldBeEmpty();
    }

    [Test]
    public async Task GetPermissions_UserOfAnotherWorkspace_IsForbidden()
    {
        // Act
        var exception = await Should.ThrowAsync<ApiException>(GetAsOutsiderAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        Task GetAsOutsiderAsync() => GetPermissionsAsync(Outsider, Workspace);
    }

    [Test]
    public async Task GetPermissions_WithoutWorkspace_ReportsTheMissingTenant()
    {
        // Arrange
        _factory.FakeUser.UserId = Owner;
        using var client = _factory.CreateIdentityClient();

        // Act
        var result = await client.Client.SafeGetCurrentUserPermissionsAsync();

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ApiError>().Code.ShouldBe("TENANT_NOT_RESOLVED");
    }

    private async Task<UserPermissionsDto> GetPermissionsAsync(string userId, string tenant)
    {
        _factory.FakeUser.UserId = userId;
        using var client = _factory.CreateIdentityClient(tenant);

        return await client.Client.GetCurrentUserPermissionsAsync();
    }
}