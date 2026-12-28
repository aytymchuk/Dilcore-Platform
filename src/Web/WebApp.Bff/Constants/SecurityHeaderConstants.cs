namespace Dilcore.WebApp.Bff.Constants;

internal static class SecurityHeaderConstants
{
    /// <summary>Inline styles are allowed because the toast library adds its CSS from JavaScript.</summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; style-src 'self' 'unsafe-inline'; object-src 'none'; " +
        "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public const string NoSniff = "nosniff";
    public const string ReferrerPolicyHeader = "Referrer-Policy";
    public const string ReferrerPolicy = "strict-origin-when-cross-origin";
}