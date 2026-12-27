namespace Dilcore.Authentication.Http.Extensions;

internal static class AuthenticationConfigurationConstants
{
    public const string Auth0Section = "AuthenticationSettings:Auth0";
    public const string ClerkSection = "AuthenticationSettings:Clerk";
    public const string AccessTokenType = "at+jwt";
    public const string BearerPrefix = "Bearer ";
    public const string MissingProviderMessage =
        "At least one authentication provider must be configured. Set AuthenticationSettings:Auth0 or AuthenticationSettings:Clerk.";
    public const string IncompleteAuth0Message =
        "AuthenticationSettings:Auth0 requires Domain and Audience.";
    public const string IncompleteClerkMessage =
        "AuthenticationSettings:Clerk requires Authority and Audience.";
}