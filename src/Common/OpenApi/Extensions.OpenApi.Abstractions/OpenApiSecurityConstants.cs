namespace Dilcore.Extensions.OpenApi.Abstractions;

/// <summary>
/// Security and authentication constants for OpenAPI.
/// </summary>
public static class OpenApiSecurityConstants
{
    public const string Auth0SchemeName = "auth0";
    public const string BearerSchemeName = "Bearer";

    public const string BearerHttpScheme = "bearer";
    public const string OAuth2Scheme = "OAuth2";
    public const string BearerFormat = "JWT";

    public const string OpenIdScope = "openid";
    public const string OpenIdScopeDescription = "OpenID Connect scope";

    public const string AudienceParameter = "audience";

    public const string BearerDescription = "Enter your JWT Bearer token";
    public const string Auth0Description = "Auth0 OAuth2 authentication";
}
