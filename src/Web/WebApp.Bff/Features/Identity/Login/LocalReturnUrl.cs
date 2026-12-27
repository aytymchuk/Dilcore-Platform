using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Features.Identity.Login;

/// <summary>Keeps sign-in from sending the user to another site.</summary>
internal static class LocalReturnUrl
{
    public static string OrHome(string? returnUrl) => IsLocal(returnUrl) ? returnUrl! : RouteConstants.Home;

    private static bool IsLocal(string? url)
    {
        // Browsers drop control characters, which could turn a path into another host.
        if (string.IsNullOrEmpty(url) || url[0] != '/' || url.Any(char.IsControl))
        {
            return false;
        }

        return url.Length == 1 || (url[1] != '/' && url[1] != '\\');
    }
}