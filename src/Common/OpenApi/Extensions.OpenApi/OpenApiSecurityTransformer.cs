namespace Dilcore.Extensions.OpenApi;

/// <summary>
/// OpenAPI document transformer that adds security schemes for Bearer token and OAuth2 authentication.
/// </summary>
internal sealed class OpenApiSecurityTransformer(OpenApiSettings settings) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        InitializeComponents(document);
        AddBearerSecurityScheme(document);
        AddOAuth2SecurityScheme(document);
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

    private void AddOAuth2SecurityScheme(OpenApiDocument document)
    {
        if (!HasOAuthUrls())
        {
            return;
        }

        document.Components!.SecuritySchemes![OpenApiSecurityConstants.OAuth2SchemeName] = CreateOAuth2SecurityScheme();
    }

    private bool HasOAuthUrls()
    {
        var authentication = settings.Authentication;
        var hasAuthorizationUrl = !string.IsNullOrWhiteSpace(authentication?.AuthorizationUrl);
        var hasTokenUrl = !string.IsNullOrWhiteSpace(authentication?.TokenUrl);
        return hasAuthorizationUrl && hasTokenUrl;
    }

    private OpenApiSecurityScheme CreateOAuth2SecurityScheme()
    {
        return new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Scheme = OpenApiSecurityConstants.OAuth2Scheme,
            Description = OpenApiSecurityConstants.OAuth2Description,
            Flows = CreateOAuth2Flows()
        };
    }

    private OpenApiOAuthFlows CreateOAuth2Flows()
    {
        var scopes = new Dictionary<string, string>
        {
            { OpenApiSecurityConstants.OpenIdScope, OpenApiSecurityConstants.OpenIdScopeDescription }
        };

        return new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri(settings.Authentication!.AuthorizationUrl!),
                TokenUrl = new Uri(settings.Authentication.TokenUrl!),
                Scopes = scopes
            }
        };
    }

    private void AddSecurityRequirements(OpenApiDocument document)
    {
        var bearerRequirement = CreateBearerRequirement(document);
        if (!HasOAuthUrls())
        {
            document.Security = [bearerRequirement];
            return;
        }

        document.Security = [bearerRequirement, CreateOAuth2Requirement(document)];
    }

    private static OpenApiSecurityRequirement CreateBearerRequirement(OpenApiDocument document)
    {
        return new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(OpenApiSecurityConstants.BearerSchemeName, document)] = new List<string>()
        };
    }

    private static OpenApiSecurityRequirement CreateOAuth2Requirement(OpenApiDocument document)
    {
        return new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(OpenApiSecurityConstants.OAuth2SchemeName, document)] =
                new List<string> { OpenApiSecurityConstants.OpenIdScope }
        };
    }
}