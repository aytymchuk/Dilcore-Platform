using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class TestHostIsolationTests
{
    private const string AppConfigEndpointKey = "AppConfigEndpoint";

    [TearDown]
    public void TearDown() => Environment.SetEnvironmentVariable(AppConfigEndpointKey, null);

    [Test]
    public void BffFactory_EndpointInProcessEnvironment_LeavesAppConfigurationOff()
    {
        // Arrange
        Environment.SetEnvironmentVariable(AppConfigEndpointKey, "https://app-config.invalid");
        using var factory = new BffFactory("Production");

        // Act
        var configuration = factory.Services.GetRequiredService<IConfiguration>();

        // Assert
        configuration[AppConfigEndpointKey].ShouldBeNullOrEmpty();
    }
}