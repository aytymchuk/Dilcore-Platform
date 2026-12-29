namespace Dilcore.WebApp.Bff.Constants;

internal static class AuthenticationConstants
{
    public const string SessionCookieName = "__Host-dilcore-session";
    public const string SessionKeyItem = "bff.session.key";
    public const string SessionCachePrefix = "bff:session:";
    public const string TicketProtectionPurpose = "Dilcore.WebApp.Bff.SessionTicket";

    public const string AccessToken = "access_token";
    public const string RefreshToken = "refresh_token";
    public const string IdToken = "id_token";
    public const string ExpiresAt = "expires_at";

    public const string EmailClaim = "email";

    public const string IncompleteClientMessage =
        "AuthenticationSettings:Clerk needs Authority, Audience, ClientId and ClientSecret.";

    public static readonly string[] Scopes = ["openid", "profile", "email", "offline_access"];

    /// <summary>Clerk ends its own session after at most seven days.</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

    /// <summary>An access token this close to its end is replaced before it fails.</summary>
    public static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);
}