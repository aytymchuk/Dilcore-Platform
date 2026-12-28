using Dilcore.Identity.Actors.Abstractions;
using Dilcore.Identity.Core.Abstractions;
using Dilcore.Identity.Domain;
using Dilcore.Tenancy.Actors.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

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
        await SeedOwnerAsync(factory, fakeUser.UserId, fakeUser.TenantId);
    }

    public static async Task SeedOwnerAsync(CustomWebApplicationFactory factory, string userId, string tenantId)
    {
        using var scope = factory.Services.CreateScope();
        var userGrain = scope.ServiceProvider.GetRequiredService<IGrainFactory>().GetGrain<IUserGrain>(userId);

        // An unregistered user has no email, and only one user may be saved without one.
        await userGrain.RegisterAsync($"{userId}@example.com", "Test", "User");
        await userGrain.AssignTenantOwnerAsync(tenantId);
    }

    /// <summary>
    /// Saves a user with a role that cannot be assigned through a grain yet.
    /// Call it before anything activates the user's grain.
    /// </summary>
    public static async Task SeedMemberAsync(
        CustomWebApplicationFactory factory,
        string userId,
        string tenantId,
        string role)
    {
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var result = await repository.StoreAsync(CreateMember(userId, tenantId, role));
        result.IsSuccess.ShouldBeTrue();
    }

    // Without an ETag the repository inserts, as it does for a user the grain registers.
    private static User CreateMember(string userId, string tenantId, string role)
    {
        return new User
        {
            Id = Guid.CreateVersion7(),
            IdentityId = userId,
            Email = $"{userId}@example.com",
            FirstName = "Test",
            LastName = "Member",
            Tenants = [new Dilcore.Identity.Domain.TenantAccess { TenantId = tenantId, Roles = [role] }]
        };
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