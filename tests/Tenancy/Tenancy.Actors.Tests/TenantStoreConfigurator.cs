using Dilcore.Authentication.Abstractions;
using Dilcore.Tenancy.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Dilcore.Tenancy.Actors.Tests;

public class TenantStoreConfigurator : ISiloConfigurator
{
    // Shared with the tests, which change tenants behind a grain's back.
    public static InMemoryTenantRepository Repository { get; } = new();

    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddTenancyActors();
        siloBuilder.AddMemoryGrainStorage("UserStore");
        siloBuilder.UseInMemoryReminderService();
        siloBuilder.ConfigureServices(AddTestServices);
    }

    private static void AddTestServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddLogging();
        services.AddSingleton(Repository);
        services.AddSingleton<ITenantRepository>(Repository);

        var userContext = new UserContext("test-user-id", "test@example.com", "Test User", [], [], []);
        services.AddSingleton<IUserContext>(userContext);

        var mockResolver = new Mock<IUserContextResolver>();
        IUserContext? outContext = userContext;
        mockResolver.Setup(r => r.TryResolve(out outContext)).Returns(true);
        mockResolver.Setup(r => r.Resolve()).Returns(userContext);
        services.AddSingleton<IUserContextResolver>(mockResolver.Object);
    }
}