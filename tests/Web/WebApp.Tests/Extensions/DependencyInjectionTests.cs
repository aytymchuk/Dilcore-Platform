using Dilcore.WebApp.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;

namespace Dilcore.WebApp.Tests.Extensions;

public class DependencyInjectionTests
{
    [Test]
    public void AddWebAppServices_RegistersExpectedServices()
    {
        // Act
        var services = CreateConfiguredServices();
        var provider = services.BuildServiceProvider(validateScopes: true);

        // Assert
        AssertExpectedServicesRegistered(provider);
    }

    private static ServiceCollection CreateConfiguredServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddWebAppServices(CreateConfiguration(), CreateDevelopmentEnvironment().Object);
        services.AddScoped<NavigationManager, FakeNavigationManager>();
        return services;
    }

    private static IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(CreateSettings())
            .Build();
    }

    private static Dictionary<string, string?> CreateSettings()
    {
        return new Dictionary<string, string?>
        {
            {"AuthenticationSettings:Auth0:Domain", "test-domain"},
            {"AuthenticationSettings:Auth0:ClientId", "test-client-id"},
            {"AuthenticationSettings:Auth0:ClientSecret", "test-client-secret"},
            {"AuthenticationSettings:Auth0:Audience", "test-audience"},
            {"TelemetrySettings:ApplicationInsightsConnectionString", "InstrumentationKey=test-key;"},
            {"ApplicationSettings:Name", "TestApp"},
            {"ApiSettings:BaseUrl", "http://localhost"},
            {"ApiSettings:Retries", "3"}
        };
    }

    private static Mock<IWebHostEnvironment> CreateDevelopmentEnvironment()
    {
        var mockEnvironment = new Mock<IWebHostEnvironment>();
        mockEnvironment.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnvironment.Setup(e => e.ApplicationName).Returns("TestApp");
        return mockEnvironment;
    }

    private static void AssertExpectedServicesRegistered(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetService<ISnackbar>().ShouldNotBeNull();
        scope.ServiceProvider.GetService<AuthenticationStateProvider>().ShouldNotBeNull();
        scope.ServiceProvider.GetService<IAuthorizationService>().ShouldNotBeNull();
        scope.ServiceProvider.GetService<NavigationManager>().ShouldNotBeNull();
    }
}