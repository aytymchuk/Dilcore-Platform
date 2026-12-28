namespace Dilcore.WebApp.Bff.Tests;

internal static class ClerkTestSettings
{
    public const string Authority = "https://clerk.test.local";
    public const string Audience = "https://api.test.local";
    public const string ClientId = "bff-client";
    public const string ClientSecret = "bff-secret";

    public const string AuthorityKey = "AuthenticationSettings:Clerk:Authority";
    public const string AudienceKey = "AuthenticationSettings:Clerk:Audience";
    public const string ClientIdKey = "AuthenticationSettings:Clerk:ClientId";
    public const string ClientSecretKey = "AuthenticationSettings:Clerk:ClientSecret";

    public static void Apply(IDictionary<string, string?> settings)
    {
        settings[AuthorityKey] = Authority;
        settings[AudienceKey] = Audience;
        settings[ClientIdKey] = ClientId;
        settings[ClientSecretKey] = ClientSecret;
    }
}