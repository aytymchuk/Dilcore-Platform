namespace Dilcore.WebApp.Helpers;

public static class UrlHelper
{
    public static bool IsLocalUrl(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        if (url[0] == '/')
        {
            return IsLocalSlashUrl(url);
        }

        return IsLocalTildeUrl(url);
    }

    private static bool IsLocalSlashUrl(string url)
    {
        if (url.Length == 1)
        {
            return true;
        }

        return url[1] != '/' && url[1] != '\\';
    }

    private static bool IsLocalTildeUrl(string url)
    {
        if (url[0] != '~' || url.Length <= 1 || url[1] != '/')
        {
            return false;
        }

        if (url.Length == 2)
        {
            return true;
        }

        return url[2] != '/' && url[2] != '\\';
    }
}
