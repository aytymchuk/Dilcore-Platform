using Dilcore.Authentication.Auth0;
using Microsoft.Extensions.Configuration;

namespace Dilcore.Authentication.Http.Extensions;

internal static class AuthenticationProviderReader
{
    public static IReadOnlyList<IAuthenticationProvider> Read(IConfiguration configuration)
    {
        var providers = new List<IAuthenticationProvider>();
        AddAuth0(providers, configuration);
        AddClerk(providers, configuration);
        EnsureAnyProvider(providers);
        return providers;
    }

    private static void AddAuth0(List<IAuthenticationProvider> providers, IConfiguration configuration)
    {
        var section = configuration.GetSection(AuthenticationConfigurationConstants.Auth0Section);
        if (!section.Exists())
        {
            return;
        }

        providers.Add(new Auth0AuthenticationProvider(ReadAuth0Settings(section)));
    }

    private static Auth0Settings ReadAuth0Settings(IConfiguration section)
    {
        var settings = section.Get<Auth0Settings>() ?? new Auth0Settings();
        if (IsIncompleteAuth0(settings))
        {
            throw new InvalidOperationException(AuthenticationConfigurationConstants.IncompleteAuth0Message);
        }

        return settings;
    }

    private static bool IsIncompleteAuth0(Auth0Settings settings)
    {
        return string.IsNullOrWhiteSpace(settings.Domain) || string.IsNullOrWhiteSpace(settings.Audience);
    }

    private static void AddClerk(List<IAuthenticationProvider> providers, IConfiguration configuration)
    {
        var section = configuration.GetSection(AuthenticationConfigurationConstants.ClerkSection);
        if (!section.Exists())
        {
            return;
        }

        providers.Add(new ClerkAuthenticationProvider(ReadClerkSettings(section)));
    }

    private static ClerkSettings ReadClerkSettings(IConfiguration section)
    {
        var settings = section.Get<ClerkSettings>() ?? new ClerkSettings();
        if (IsIncompleteClerk(settings))
        {
            throw new InvalidOperationException(AuthenticationConfigurationConstants.IncompleteClerkMessage);
        }

        return settings;
    }

    private static bool IsIncompleteClerk(ClerkSettings settings)
    {
        return string.IsNullOrWhiteSpace(settings.Authority) || string.IsNullOrWhiteSpace(settings.Audience);
    }

    private static void EnsureAnyProvider(List<IAuthenticationProvider> providers)
    {
        if (providers.Count == 0)
        {
            throw new InvalidOperationException(AuthenticationConfigurationConstants.MissingProviderMessage);
        }
    }
}