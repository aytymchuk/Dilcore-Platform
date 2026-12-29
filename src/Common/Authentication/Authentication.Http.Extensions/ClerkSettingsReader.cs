using Microsoft.Extensions.Configuration;

namespace Dilcore.Authentication.Http.Extensions;

internal static class ClerkSettingsReader
{
    public static ClerkSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection(AuthenticationConfigurationConstants.ClerkSection);
        var settings = section.Get<ClerkSettings>() ?? new ClerkSettings();
        if (IsIncomplete(settings))
        {
            throw new InvalidOperationException(AuthenticationConfigurationConstants.IncompleteClerkMessage);
        }

        return settings;
    }

    private static bool IsIncomplete(ClerkSettings settings)
    {
        return string.IsNullOrWhiteSpace(settings.Authority) || string.IsNullOrWhiteSpace(settings.Audience);
    }
}