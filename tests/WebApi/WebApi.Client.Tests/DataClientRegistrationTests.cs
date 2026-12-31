using Dilcore.WebApi.Client.Clients;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class DataClientRegistrationTests
{
    [Test]
    public void AddPlatformApiClients_WithEmptyDataClient_DoesNotFailExistingClients()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddPlatformApiClients(ConfigureOptions);
        using var provider = services.BuildServiceProvider();

        // Act
        var blueprintsClient = provider.GetService<IBlueprintsClient>();
        var dataClient = provider.GetService<IDataClient>();

        // Assert
        blueprintsClient.ShouldNotBeNull();
        dataClient.ShouldBeNull();
    }

    private static void ConfigureOptions(ApiSettings options)
    {
        options.BaseUrl = new Uri("https://example.test/");
    }
}