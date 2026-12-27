using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Dilcore.Authentication.Http.Extensions.Tests;

[TestFixture]
public class AuthenticationRegistrationTests
{
    [Test]
    public async Task AddPlatformAuthentication_Auth0Only_RegistersAuth0AndSelector()
    {
        // Arrange
        var services = CreateServices(CreateAuth0OnlyConfiguration());

        // Act
        var schemes = await GetSchemeNamesAsync(services);

        // Assert
        schemes.ShouldContain(AuthenticationSchemeConstants.Selector);
        schemes.ShouldContain(AuthenticationSchemeConstants.Auth0);
        schemes.ShouldNotContain(AuthenticationSchemeConstants.Clerk);
    }

    [Test]
    public async Task AddPlatformAuthentication_ClerkOnly_RegistersClerkAndSelector()
    {
        // Arrange
        var services = CreateServices(CreateClerkOnlyConfiguration());

        // Act
        var schemes = await GetSchemeNamesAsync(services);

        // Assert
        schemes.ShouldContain(AuthenticationSchemeConstants.Selector);
        schemes.ShouldContain(AuthenticationSchemeConstants.Clerk);
        schemes.ShouldNotContain(AuthenticationSchemeConstants.Auth0);
    }

    [Test]
    public async Task AddPlatformAuthentication_BothProviders_RegistersBothSchemes()
    {
        // Arrange
        var services = CreateServices(CreateBothProvidersConfiguration());

        // Act
        var schemes = await GetSchemeNamesAsync(services);

        // Assert
        schemes.ShouldContain(AuthenticationSchemeConstants.Auth0);
        schemes.ShouldContain(AuthenticationSchemeConstants.Clerk);
        schemes.ShouldContain(AuthenticationSchemeConstants.Selector);
    }

    [Test]
    public void AddPlatformAuthentication_PartialAuth0Settings_Throws()
    {
        // Arrange
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["AuthenticationSettings:Auth0:Domain"] = "test.auth0.com"
        });

        // Act & Assert
        Should.Throw<InvalidOperationException>(RegisterPartialAuth0);

        void RegisterPartialAuth0() => CreateServices(configuration);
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

    private static IConfiguration CreateAuth0OnlyConfiguration()
    {
        return CreateConfiguration(CreateAuth0Values());
    }

    private static IConfiguration CreateClerkOnlyConfiguration()
    {
        return CreateConfiguration(CreateClerkValues());
    }

    private static IConfiguration CreateBothProvidersConfiguration()
    {
        var values = CreateAuth0Values();
        foreach (var pair in CreateClerkValues())
        {
            values[pair.Key] = pair.Value;
        }

        return CreateConfiguration(values);
    }

    private static Dictionary<string, string?> CreateAuth0Values()
    {
        return new Dictionary<string, string?>
        {
            ["AuthenticationSettings:Auth0:Domain"] = "test.auth0.com",
            ["AuthenticationSettings:Auth0:Audience"] = "test-audience"
        };
    }

    private static Dictionary<string, string?> CreateClerkValues()
    {
        return new Dictionary<string, string?>
        {
            ["AuthenticationSettings:Clerk:Authority"] = "https://clerk.example.com",
            ["AuthenticationSettings:Clerk:Audience"] = "https://localhost:7191"
        };
    }

    private static IConfiguration CreateConfiguration(Dictionary<string, string?> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}