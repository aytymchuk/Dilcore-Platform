using System.Net;
using Dilcore.Identity.Actors.Abstractions;
using Dilcore.Tenancy.Actors.Abstractions;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using TenantDto = Dilcore.Tenancy.Contracts.Tenants.TenantDto;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using Shouldly;
using static Dilcore.WebApi.IntegrationTests.Infrastructure.BaseIntegrationTest;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>
/// Integration tests for Tenant endpoints (/tenants).
/// </summary>
[TestFixture]
public class TenantEndpointTests
{
    private CustomWebApplicationFactory _factory = null!;
    private IDisposableClient<ITenancyClient> _tenancyClient = null!;

    [OneTimeSetUp]
    public void SetUpFactory()
    {
        _factory = new CustomWebApplicationFactory();
    }

    [SetUp]
    public async Task SetUpClientAsync()
    {
        ResetFakeUser();
        _tenancyClient = _factory.CreateTypedClient<ITenancyClient>();
        await SeedUserAsync(_factory, _factory.FakeUser.UserId);
    }

    [TearDown]
    public void TearDownClient()
    {
        _tenancyClient?.Dispose();
    }

    [OneTimeTearDown]
    public async Task TearDownFactoryAsync()
    {
        await _factory.DisposeAsync();
    }

    #region POST /tenants

    [Test]
    public async Task CreateTenant_ShouldReturnOk_WhenValidRequest()
    {
        // Arrange
        var uniqueName = $"My New Tenant {Guid.CreateVersion7():N}";
        var request = new CreateTenantDto { Name = uniqueName, Description = "A test tenant" };

        // Act
        var result = await _tenancyClient.Client.CreateTenantAsync(request);

        // Assert
        result.ShouldNotBeNull();
        result.Name.ShouldBe(uniqueName);
        result.Description.ShouldBe("A test tenant");
        result.Name.ShouldNotBeNullOrEmpty();
    }

    [Test]
    public async Task CreateTenant_ShouldReturnKebabCaseName()
    {
        // Arrange
        var uniqueId = Guid.CreateVersion7().ToString("N");
        var request = new CreateTenantDto { Name = $"Test Tenant With Spaces {uniqueId}", Description = "Testing kebab-case" };

        // Act
        var result = await _tenancyClient.Client.CreateTenantAsync(request);

        // Assert
        result.ShouldNotBeNull();
        result.SystemName.ShouldBe($"test-tenant-with-spaces-{uniqueId}");
    }

    [Test]
    public async Task CreateTenant_ShouldReturnConflict_WhenTenantAlreadyExists()
    {
        // Arrange
        var request = new CreateTenantDto { Name = $"Duplicate Tenant {Guid.CreateVersion7():N}", Description = "First creation" };

        // Act
        await _tenancyClient.Client.CreateTenantAsync(request);
        var exception = await Should.ThrowAsync<ApiException>(CreateDuplicateTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        Task<TenantDto> CreateDuplicateTenantAsync() => _tenancyClient.Client.CreateTenantAsync(request);
    }

    [Test]
    public async Task CreateTenant_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Arrange
        _factory.FakeUser.IsAuthenticated = false;
        var request = new CreateTenantDto { Name = "Unauthorized Tenant", Description = "Should fail" };

        // Act
        var exception = await Should.ThrowAsync<ApiException>(CreateUnauthorizedTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        Task<TenantDto> CreateUnauthorizedTenantAsync() => _tenancyClient.Client.CreateTenantAsync(request);
    }

    [Test]
    public async Task CreateTenant_ShouldReturnBadRequest_WhenNameIsEmpty()
    {
        // Arrange
        var request = new CreateTenantDto { Name = string.Empty, Description = "Valid Description" };

        // Act
        var exception = await Should.ThrowAsync<ApiException>(CreateEmptyNameTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Task<TenantDto> CreateEmptyNameTenantAsync() => _tenancyClient.Client.CreateTenantAsync(request);
    }

    [Test]
    public async Task CreateTenant_ShouldReturnBadRequest_WhenNameIsTooLong()
    {
        // Arrange
        var request = new CreateTenantDto { Name = new string('a', 101), Description = "Valid Description" };

        // Act
        var exception = await Should.ThrowAsync<ApiException>(CreateLongNameTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Task<TenantDto> CreateLongNameTenantAsync() => _tenancyClient.Client.CreateTenantAsync(request);
    }

    [Test]
    public async Task CreateTenant_ShouldReturnBadRequest_WhenUserNotRegistered()
    {
        // Arrange
        _factory.FakeUser.UserId = $"unregistered-user-{Guid.CreateVersion7():N}";
        var request = new CreateTenantDto { Name = "Unregistered User Tenant", Description = "Should fail" };

        // Act
        var exception = await Should.ThrowAsync<ApiException>(CreateUnregisteredUserTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Task<TenantDto> CreateUnregisteredUserTenantAsync() => _tenancyClient.Client.CreateTenantAsync(request);
    }

    #endregion

    #region GET /tenants

    [Test]
    public async Task GetTenant_ShouldReturnOk_WhenTenantExists()
    {
        // Arrange
        var createdTenant = await CreateTenantAsync($"existing-tenant-{Guid.CreateVersion7():N}", "Existing tenant");
        using var tenantClientWrapper = _factory.CreateTypedClient<ITenancyClient>(createdTenant.SystemName);

        // Act
        var result = await tenantClientWrapper.Client.GetTenantAsync();

        // Assert
        result.ShouldNotBeNull();
        result.SystemName.ShouldBe(createdTenant.SystemName);
        result.Name.ShouldBe(createdTenant.Name);
    }

    [Test]
    public async Task GetTenant_ShouldReturnBadRequest_WhenTenantCannotBeResolved()
    {
        // Arrange
        using var tenantClientWrapper = _factory.CreateTypedClient<ITenancyClient>("nonexistent-tenant");

        // Act
        var exception = await Should.ThrowAsync<ApiException>(GetUnresolvedTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Task<TenantDto> GetUnresolvedTenantAsync() => tenantClientWrapper.Client.GetTenantAsync();
    }

    [Test]
    public async Task GetTenant_ShouldReturnBadRequest_WhenNoTenantHeader()
    {
        // Act
        var exception = await Should.ThrowAsync<ApiException>(GetTenantWithoutHeaderAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        Task<TenantDto> GetTenantWithoutHeaderAsync() => _tenancyClient.Client.GetTenantAsync();
    }

    [Test]
    public async Task GetTenant_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Arrange
        var uniqueSuffix = Guid.CreateVersion7().ToString("N");
        var tenantId = $"auth-test-tenant-{uniqueSuffix}";
        await SeedTenantGrainAsync(tenantId, $"auth-test-tenant-{uniqueSuffix}");
        _factory.FakeUser.IsAuthenticated = false;
        using var tenantClientWrapper = _factory.CreateTypedClient<ITenancyClient>(tenantId);

        // Act
        var exception = await Should.ThrowAsync<ApiException>(GetUnauthorizedTenantAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        Task<TenantDto> GetUnauthorizedTenantAsync() => tenantClientWrapper.Client.GetTenantAsync();
    }

    #endregion

    #region GET /tenants (List)

    [Test]
    public async Task GetTenantsList_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Arrange
        _factory.FakeUser.IsAuthenticated = false;

        // Act
        var exception = await Should.ThrowAsync<ApiException>(GetTenantsListCallAsync);

        // Assert
        exception.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetTenantsList_ShouldReturnEmptyList_WhenUserHasNoTenants()
    {
        // Act
        var result = await _tenancyClient.Client.GetTenantsListAsync();

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeEmpty();
    }

    [Test]
    public async Task GetTenantsList_ShouldReturnSingleTenant_WhenUserHasOneTenant()
    {
        // Arrange
        var uniqueName = $"Single Tenant {Guid.CreateVersion7():N}";
        var createdTenant = await CreateTenantAsync(uniqueName, "Single tenant test");

        // Act
        var result = await _tenancyClient.Client.GetTenantsListAsync();

        // Assert
        result.ShouldNotBeNull();
        result.ShouldHaveSingleItem();
        result[0].SystemName.ShouldBe(createdTenant.SystemName);
        result[0].Name.ShouldBe(createdTenant.Name);
    }

    [Test]
    public async Task GetTenantsList_ShouldReturnMultipleTenants_WhenUserHasMultipleTenants()
    {
        // Arrange
        var uniqueSuffix = Guid.CreateVersion7().ToString("N");
        var tenant1 = await CreateTenantAsync($"Tenant One {uniqueSuffix}", "First tenant");
        var tenant2 = await CreateTenantAsync($"Tenant Two {uniqueSuffix}", "Second tenant");
        var tenant3 = await CreateTenantAsync($"Tenant Three {uniqueSuffix}", "Third tenant");

        // Act
        var result = await _tenancyClient.Client.GetTenantsListAsync();

        // Assert
        AssertTenantListContains(result, tenant1.SystemName, tenant2.SystemName, tenant3.SystemName);
    }

    [Test]
    public async Task GetTenantsList_ShouldReturnDifferentLists_ForDifferentUsers()
    {
        // Arrange
        var userAId = _factory.FakeUser.UserId;

        // Act
        var userATenant = await CreateTenantAsync($"User A Tenant {Guid.CreateVersion7():N}", "Belongs to user A");
        var userBTenant = await CreateTenantForNewUserAsync($"test-user-b-{Guid.CreateVersion7():N}");
        var userBResult = await ListTenantsAsCurrentUserAsync();
        var userAResult = await ListTenantsAsUserAsync(userAId);

        // Assert
        AssertSingleTenant(userAResult, userATenant.SystemName);
        AssertSingleTenant(userBResult, userBTenant.SystemName);
    }

    #endregion

    private void ResetFakeUser()
    {
        _factory.FakeUser.UserId = $"test-user-{Guid.CreateVersion7():N}";
        _factory.FakeUser.TenantId = $"test-tenant-{Guid.CreateVersion7():N}";
        _factory.FakeUser.IsAuthenticated = true;
    }

    private async Task<TenantDto> CreateTenantAsync(string name, string description)
    {
        return await _tenancyClient.Client.CreateTenantAsync(new CreateTenantDto
        {
            Name = name,
            Description = description
        });
    }

    private async Task SeedTenantGrainAsync(string tenantId, string displayName)
    {
        using var scope = _factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var tenantGrain = grainFactory.GetGrain<ITenantGrain>(tenantId);
        await tenantGrain.CreateAsync(new CreateTenantGrainCommand
        {
            DisplayName = displayName,
            Description = "Tenant for auth test"
        });
    }

    private async Task<TenantDto> CreateTenantForNewUserAsync(string userId)
    {
        _factory.FakeUser.UserId = userId;
        _factory.FakeUser.TenantId = $"test-tenant-b-{Guid.CreateVersion7():N}";
        await RegisterCurrentUserAsync();

        using var userClient = _factory.CreateTypedClient<ITenancyClient>();
        return await userClient.Client.CreateTenantAsync(new CreateTenantDto
        {
            Name = $"User B Tenant {Guid.CreateVersion7():N}",
            Description = "Belongs to user B"
        });
    }

    private async Task RegisterCurrentUserAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var userGrain = grainFactory.GetGrain<IUserGrain>(_factory.FakeUser.UserId);
        await userGrain.RegisterAsync($"{_factory.FakeUser.UserId}@example.com", "User", "B");
    }

    private async Task<IReadOnlyList<TenantDto>> ListTenantsAsCurrentUserAsync()
    {
        using var client = _factory.CreateTypedClient<ITenancyClient>();
        return await client.Client.GetTenantsListAsync();
    }

    private async Task<IReadOnlyList<TenantDto>> ListTenantsAsUserAsync(string userId)
    {
        _factory.FakeUser.UserId = userId;
        return await ListTenantsAsCurrentUserAsync();
    }

    private static void AssertTenantListContains(
        IReadOnlyList<TenantDto> result,
        params string[] systemNames)
    {
        result.ShouldNotBeNull();
        result.Count.ShouldBe(systemNames.Length);
        foreach (var systemName in systemNames)
        {
            result.ShouldContain(t => t.SystemName == systemName);
        }
    }

    private static void AssertSingleTenant(
        IReadOnlyList<TenantDto> result,
        string systemName)
    {
        result.ShouldNotBeNull();
        result.ShouldHaveSingleItem();
        result[0].SystemName.ShouldBe(systemName);
    }

    private Task<IReadOnlyList<TenantDto>> GetTenantsListCallAsync() =>
        _tenancyClient.Client.GetTenantsListAsync();
}