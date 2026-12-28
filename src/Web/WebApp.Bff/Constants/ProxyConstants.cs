namespace Dilcore.WebApp.Bff.Constants;

internal static class ProxyConstants
{
    public const string PlatformApiClientName = "platform-api";

    public const string ApiPrefix = "/api";
    public const string ForwardedHeader = "Forwarded";
    public const string ForwardedHeaderPrefix = "X-Forwarded-";
    public const string BearerScheme = "Bearer";

    /// <summary>
    /// The server decodes a backslash, which a Uri turns into a slash, and leaves a slash encoded.
    /// </summary>
    public static readonly string[] HiddenSeparators = ["\\", "%2F", "%5C"];

    public static readonly string[] PlatformApiRoutes = ["/api/users/{**path}", "/api/tenants/{**path}"];

    /// <summary>Longer than a cold start of the API, and shorter than the 240 seconds of the ingress.</summary>
    public static readonly TimeSpan ActivityTimeout = TimeSpan.FromSeconds(120);

    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);
}