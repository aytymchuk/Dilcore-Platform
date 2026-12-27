namespace Dilcore.Extensions.OpenApi.Abstractions;

/// <summary>
/// Security and authentication constants for OpenAPI.
/// </summary>
public static class OpenApiSecurityConstants
{
    public const string OAuth2SchemeName = "oauth2";
    public const string BearerSchemeName = "Bearer";

    public const string BearerHttpScheme = "bearer";
    public const string OAuth2Scheme = "OAuth2";
    public const string BearerFormat = "JWT";

    public const string OpenIdScope = "openid";
    public const string OpenIdScopeDescription = "OpenID Connect scope";

    public const string ResourceParameter = "resource";

    public const string BearerDescription = "Enter your JWT Bearer token";
    public const string OAuth2Description = "OAuth2 authentication";
}