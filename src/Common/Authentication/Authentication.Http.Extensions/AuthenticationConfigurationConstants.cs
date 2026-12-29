namespace Dilcore.Authentication.Http.Extensions;

internal static class AuthenticationConfigurationConstants
{
    public const string ClerkSection = "AuthenticationSettings:Clerk";
    public const string AccessTokenType = "at+jwt";
    public const string IncompleteClerkMessage =
        "AuthenticationSettings:Clerk requires Authority and Audience.";
}