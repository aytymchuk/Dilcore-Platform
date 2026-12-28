using Dilcore.Identity.Contracts.Register;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.WebApi.Client.Clients;
using Refit;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The clients of the Platform API work through the proxy, so paths and DTOs cannot drift.</summary>
[TestFixture]
public class ApiProxyContractTests : ApiProxyTestBase
{
    private IIdentityClient Identity => RestService.For<IIdentityClient>(Spa);

    private ITenancyClient Tenancy => RestService.For<ITenancyClient>(Spa);

    [Test]
    public async Task GetCurrentUser_WithSession_ReturnsTheApiUser()
    {
        // Act
        var user = await Identity.GetCurrentUserAsync();

        // Assert
        user.ShouldBe(StubPlatformApi.User);
    }

    [Test]
    public async Task RegisterUser_WithSession_ForwardsTheBody()
    {
        // Act
        var user = await Identity.RegisterUserAsync(new RegisterUserDto("ada@example.com", "Ada", "Lovelace"));

        // Assert
        user.ShouldBe(StubPlatformApi.User);
        Api.Requests.ShouldHaveSingleItem().Body.ShouldContain("\"firstName\":\"Ada\"");
    }

    [Test]
    public async Task CreateTenant_WithSession_ReturnsTheCreatedTenant()
    {
        // Act
        var tenant = await Tenancy.CreateTenantAsync(new CreateTenantDto { Name = "Acme" });

        // Assert
        tenant.SystemName.ShouldBe(StubPlatformApi.Tenant.SystemName);
        Api.Requests.ShouldHaveSingleItem().Method.ShouldBe("POST");
    }

    [Test]
    public async Task GetTenants_WithSession_ReturnsTheList()
    {
        // Act
        var tenants = await Tenancy.GetTenantsListAsync();

        // Assert
        tenants.ShouldHaveSingleItem().SystemName.ShouldBe(StubPlatformApi.Tenant.SystemName);
    }

    [Test]
    public async Task GetCurrentTenant_WithSession_ReturnsTheTenant()
    {
        // Act
        var tenant = await Tenancy.GetTenantAsync();

        // Assert
        tenant.Name.ShouldBe(StubPlatformApi.Tenant.Name);
    }
}