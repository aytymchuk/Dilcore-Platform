namespace Dilcore.WebApp.Bff.Constants;

internal static class CacheConstants
{
    /// <summary>Vite puts a content hash in asset names, so a file under a name never changes.</summary>
    public const string Immutable = "public, max-age=31536000, immutable";
    public const string Revalidate = "no-cache";
    public const string NoStore = "no-store";
}