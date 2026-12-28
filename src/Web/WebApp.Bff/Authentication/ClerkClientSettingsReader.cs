using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;

namespace Dilcore.WebApp.Bff.Authentication;

internal static class ClerkClientSettingsReader
{
    public static ClerkClientSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection(ClerkClientSettings.SectionName);
        var settings = section.Get<ClerkClientSettings>() ?? new ClerkClientSettings();
        if (settings.HasClient && IsIncomplete(settings))
        {
            throw new InvalidOperationException(AuthenticationConstants.IncompleteClientMessage);
        }

        return settings;
    }

    private static bool IsIncomplete(ClerkClientSettings settings)
    {
        string[] required = [settings.Authority, settings.Audience, settings.ClientId, settings.ClientSecret];

        return required.Any(string.IsNullOrWhiteSpace);
    }
}