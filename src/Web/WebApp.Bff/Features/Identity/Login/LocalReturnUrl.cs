using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Features.Identity.Login;

/// <summary>Keeps sign-in from sending the user to another site.</summary>
internal static class LocalReturnUrl
{
    public static string OrHome(string? returnUrl) => IsLocal(returnUrl) ? returnUrl! : RouteConstants.Home;

    private static bool IsLocal(string? url)
    {
        // A second slash or backslash would name another host.
        var isRootedPath = url is ['/'] or ['/', not ('/' or '\\'), ..];

        return isRootedPath && url!.All(IsPrintable);
    }

    // Browsers drop control characters, which could turn a path into another host.
    private static bool IsPrintable(char character) => !char.IsControl(character);
}