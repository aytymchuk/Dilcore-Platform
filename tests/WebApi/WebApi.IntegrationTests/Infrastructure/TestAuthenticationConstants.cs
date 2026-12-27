namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

internal static class TestAuthenticationConstants
{
    public const string Auth0Issuer = "https://test.auth0.com/";
    public const string Auth0Audience = "test-audience";
    public const string ClerkIssuer = "https://clerk.test.local";
    public const string ClerkAudience = "https://localhost:7191";
    public const string AccessTokenType = "at+jwt";
    public const string SessionTokenType = "JWT";
    public const string UnknownIssuer = "https://unknown.test.local";
    public const string OtherAudience = "https://other.example.com";
    public const int ExpiredMinutes = -10;
    public const int ValidMinutes = 30;
}