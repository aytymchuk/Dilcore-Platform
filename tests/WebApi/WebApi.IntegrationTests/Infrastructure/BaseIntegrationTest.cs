using Dilcore.Identity.Actors.Abstractions;
using Dilcore.Tenancy.Actors.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

[TestFixture]
public abstract class BaseIntegrationTest
{
    protected CustomWebApplicationFactory Factory { get; private set; } = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        Factory = new CustomWebApplicationFactory();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        await Factory.DisposeAsync();
    }

    public static async Task SeedUserAsync(CustomWebApplicationFactory factory, string userId)
    {
        using var scope = factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var userGrain = grainFactory.GetGrain<IUserGrain>(userId);
        await userGrain.RegisterAsync($"{userId}@example.com", "Test", "User");
    }

    public static async Task SeedTenantAsync(CustomWebApplicationFactory factory, string tenantId)
    {
        using var scope = factory.Services.CreateScope();
        var grainFactory = scope.ServiceProvider.GetRequiredService<IGrainFactory>();
        var tenantGrain = grainFactory.GetGrain<ITenantGrain>(tenantId);

        var existing = await tenantGrain.GetAsync();
        if (existing is null)
        {
            await CreateSeedTenantAsync(tenantGrain, tenantId);
        }
    }

    public static async Task SeedUserAndTenantAsync(CustomWebApplicationFactory factory, FakeUser fakeUser)
    {
        await SeedUserAsync(factory, fakeUser.UserId);
        await SeedTenantAsync(factory, fakeUser.TenantId);
    }

    private static async Task CreateSeedTenantAsync(ITenantGrain tenantGrain, string tenantId)
    {
        await tenantGrain.CreateAsync(new CreateTenantGrainCommand
        {
            DisplayName = $"Test Tenant {tenantId}",
            Description = "Seeded for Integration Tests"
        });
    }
}
