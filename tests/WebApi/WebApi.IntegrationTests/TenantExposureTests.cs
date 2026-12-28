using System.Net;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.Infrastructure.BaseIntegrationTest;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>What a caller can learn about tenants from the answers.</summary>
[TestFixture]
public class TenantExposureTests
{
    private const string Owner = "exposure-owner";
    private const string UnknownTenant = "no-such-tenant";

    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private TenantDto _tenant = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        _factory = new CustomWebApplicationFactory();
        SignIn(Owner);
        await SeedUserAsync(_factory, Owner);

        using var tenancy = _factory.CreateTypedClient<ITenancyClient>();
        _tenant = await tenancy.Client.CreateTenantAsync(new CreateTenantDto { Name = "Exposure Probe" });
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Test]
    public async Task GetCurrentTenant_ByAnotherUser_DoesNotRevealWhetherItExists()
    {
        // Arrange
        SignIn("exposure-stranger");

        // Act
        var existing = await GetCurrentAsync(_tenant.SystemName);
        var unknown = await GetCurrentAsync(UnknownTenant);

        // Assert
        existing.Status.ShouldBe(HttpStatusCode.Forbidden);
        unknown.Status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task GetCurrentTenant_Anonymously_DoesNotRevealWhetherItExists()
    {
        // Arrange
        _factory.FakeUser.IsAuthenticated = false;

        // Act
        var existing = await GetCurrentAsync(_tenant.SystemName);
        var unknown = await GetCurrentAsync(UnknownTenant);

        // Assert
        existing.Status.ShouldBe(HttpStatusCode.Unauthorized);
        unknown.Status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetCurrentTenant_WithoutTenantHeader_ReportsTheMissingTenant()
    {
        // Arrange
        SignIn(Owner);

        // Act
        var answer = await GetCurrentAsync(null);

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.BadRequest);
        answer.Body.ShouldContain("TENANT_NOT_RESOLVED");
    }

    [Test]
    public async Task GetCurrentTenant_ByItsOwner_DoesNotReturnTheStorageIdentifier()
    {
        // Arrange
        SignIn(Owner);

        // Act
        var answer = await GetCurrentAsync(_tenant.SystemName);

        // Assert
        answer.Status.ShouldBe(HttpStatusCode.OK);
        answer.Body.ShouldNotContain("storageIdentifier", Case.Insensitive);
    }

    private void SignIn(string userId)
    {
        _factory.FakeUser.UserId = userId;
        _factory.FakeUser.IsAuthenticated = true;
    }

    private async Task<(HttpStatusCode Status, string Body)> GetCurrentAsync(string? tenant)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/tenants/current");
        if (tenant is not null)
        {
            request.Headers.Add(TenantConstants.HeaderName, tenant);
        }

        using var response = await _client.SendAsync(request);

        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}