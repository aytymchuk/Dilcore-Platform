using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Dilcore.Authentication.Http.Extensions.Tests;

[TestFixture]
public class AuthenticationRegistrationTests
{
    [Test]
    public async Task AddPlatformAuthentication_ClerkSettings_RegistersOnlyClerk()
    {
        // Arrange
        var services = CreateServices(CreateClerkOnlyConfiguration());

        // Act
        var schemes = await GetSchemeNamesAsync(services);

        // Assert
        schemes.ShouldBe([AuthenticationSchemeConstants.Clerk]);
    }

    [Test]
    public async Task AddPlatformAuthentication_ClerkSettings_MakesClerkTheDefaultScheme()
    {
        // Arrange
        await using var provider = CreateServices(CreateClerkOnlyConfiguration()).BuildServiceProvider();
        var schemes = provider.GetRequiredService<IAuthenticationSchemeProvider>();

        // Act
        var authenticate = await schemes.GetDefaultAuthenticateSchemeAsync();
        var challenge = await schemes.GetDefaultChallengeSchemeAsync();

        // Assert
        authenticate?.Name.ShouldBe(AuthenticationSchemeConstants.Clerk);
        challenge?.Name.ShouldBe(AuthenticationSchemeConstants.Clerk);
    }

    [Test]
    public void AddPlatformAuthentication_Auth0SettingsOnly_Throws()
    {
        // Arrange
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["AuthenticationSettings:Auth0:Domain"] = "test.auth0.com",
            ["AuthenticationSettings:Auth0:Audience"] = "test-audience"
        });

        // Act & Assert
        Should.Throw<InvalidOperationException>(RegisterAuth0Only);

        void RegisterAuth0Only() => CreateServices(configuration);
    }

    [Test]
    public void AddPlatformAuthentication_PartialClerkSettings_Throws()
    {
        // Arrange
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["AuthenticationSettings:Clerk:Authority"] = "https://clerk.example.com"
        });

        // Act & Assert
        Should.Throw<InvalidOperationException>(RegisterPartialClerk);

        void RegisterPartialClerk() => CreateServices(configuration);
    }

    [Test]
    public void AddPlatformAuthentication_NoProviderSettings_Throws()
    {
        // Arrange
        var configuration = CreateConfiguration([]);

        // Act & Assert
        Should.Throw<InvalidOperationException>(RegisterWithoutProviders);

        void RegisterWithoutProviders() => CreateServices(configuration);
    }

    private static ServiceCollection CreateServices(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPlatformAuthentication(configuration);
        return services;
    }

    private static async Task<string[]> GetSchemeNamesAsync(IServiceCollection services)
    {
        await using var provider = services.BuildServiceProvider();
        var schemes = await provider.GetRequiredService<IAuthenticationSchemeProvider>().GetAllSchemesAsync();
        return schemes.Select(GetSchemeName).ToArray();
    }

    private static string GetSchemeName(AuthenticationScheme scheme)
    {
        return scheme.Name;
    }

    private static IConfiguration CreateClerkOnlyConfiguration()
    {
        return CreateConfiguration(new Dictionary<string, string?>
        {
            ["AuthenticationSettings:Clerk:Authority"] = "https://clerk.example.com",
            ["AuthenticationSettings:Clerk:Audience"] = "https://localhost:7191"
        });
    }

    private static IConfiguration CreateConfiguration(Dictionary<string, string?> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}