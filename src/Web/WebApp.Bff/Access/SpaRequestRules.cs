namespace Dilcore.WebApp.Bff.Access;

/// <summary>
/// Which requests the React app itself could have sent. Browsers set Fetch Metadata and scripts
/// cannot change it. Other programs can forge it, but they have no session cookie.
/// </summary>
internal static class SpaRequestRules
{
    private const string FetchSiteHeader = "Sec-Fetch-Site";
    private const string CsrfHeader = "X-CSRF";
    private const string SameOrigin = "same-origin";

    /// <summary>A typed address or a bookmark.</summary>
    private const string DirectNavigation = "none";

    public static bool IsAppFetch(HttpRequest request) =>
        IsSameOrigin(request) && request.Headers.ContainsKey(CsrfHeader);

    public static bool IsNotAppFetch(HttpRequest request) => !IsAppFetch(request);

    public static bool IsAppNavigation(HttpRequest request) => IsSameOrigin(request);

    public static bool IsAppOrDirectNavigation(HttpRequest request) =>
        IsSameOrigin(request) || request.Headers[FetchSiteHeader] == DirectNavigation;

    private static bool IsSameOrigin(HttpRequest request) => request.Headers[FetchSiteHeader] == SameOrigin;
}