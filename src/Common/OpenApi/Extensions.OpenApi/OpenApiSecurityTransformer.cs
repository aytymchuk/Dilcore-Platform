namespace Dilcore.Extensions.OpenApi;

/// <summary>
/// OpenAPI document transformer that adds security schemes for Bearer token and OAuth2 authentication.
/// This enables the Scalar API documentation to display authentication options for Auth0.
/// </summary>
internal sealed class OpenApiSecurityTransformer(OpenApiSettings settings) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var authenticationSettings = settings.Authentication;
        if (string.IsNullOrWhiteSpace(authenticationSettings?.Domain))
        {
            return Task.CompletedTask;
        }

        InitializeComponents(document);
        AddBearerSecurityScheme(document);
        AddAuth0SecurityScheme(document, authenticationSettings.Domain);
        AddSecurityRequirements(document);

        return Task.CompletedTask;
    }

    private static void InitializeComponents(OpenApiDocument document)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    }

    private static void AddBearerSecurityScheme(OpenApiDocument document)
    {
        document.Components!.SecuritySchemes![OpenApiSecurityConstants.BearerSchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = OpenApiSecurityConstants.BearerHttpScheme,
            BearerFormat = OpenApiSecurityConstants.BearerFormat,
            Description = OpenApiSecurityConstants.BearerDescription
        };
    }

    private static void AddAuth0SecurityScheme(OpenApiDocument document, string auth0Domain)
    {
        document.Components!.SecuritySchemes![OpenApiSecurityConstants.Auth0SchemeName] = CreateAuth0SecurityScheme(auth0Domain);
    }

    private static OpenApiSecurityScheme CreateAuth0SecurityScheme(string auth0Domain)
    {
        return new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Scheme = OpenApiSecurityConstants.OAuth2Scheme,
            Description = OpenApiSecurityConstants.Auth0Description,
            Flows = CreateAuth0Flows(auth0Domain)
        };
    }

    private static OpenApiOAuthFlows CreateAuth0Flows(string auth0Domain)
    {
        var scopes = new Dictionary<string, string>
        {
            { OpenApiSecurityConstants.OpenIdScope, OpenApiSecurityConstants.OpenIdScopeDescription }
        };

        return new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri($"https://{auth0Domain}/authorize"),
                TokenUrl = new Uri($"https://{auth0Domain}/oauth/token"),
                Scopes = scopes
            }
        };
    }

    private static void AddSecurityRequirements(OpenApiDocument document)
    {
        var bearerRequirement = new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(OpenApiSecurityConstants.BearerSchemeName, document)] = new List<string>()
        };

        var oauth2Requirement = new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(OpenApiSecurityConstants.Auth0SchemeName, document)] = new List<string> { OpenApiSecurityConstants.OpenIdScope }
        };

        document.Security = [bearerRequirement, oauth2Requirement];
    }
}
