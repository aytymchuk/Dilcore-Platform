using Dilcore.Authentication.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Dilcore.Tenancy.Actors.Tests;

public class TenantStoreConfigurator : ISiloConfigurator
{
    public void Configure(ISiloBuilder siloBuilder)
    {
        siloBuilder.AddMemoryGrainStorage("TenantStore");
        siloBuilder.AddMemoryGrainStorage("UserStore");
        siloBuilder.UseInMemoryReminderService();
        siloBuilder.ConfigureServices(AddTestServices);
    }

    private static void AddTestServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        var userContext = new UserContext("test-user-id", "test@example.com", "Test User", [], [], []);
        services.AddSingleton<IUserContext>(userContext);

        var mockResolver = new Mock<IUserContextResolver>();
        IUserContext? outContext = userContext;
        mockResolver.Setup(r => r.TryResolve(out outContext)).Returns(true);
        mockResolver.Setup(r => r.Resolve()).Returns(userContext);
        services.AddSingleton<IUserContextResolver>(mockResolver.Object);
    }
}