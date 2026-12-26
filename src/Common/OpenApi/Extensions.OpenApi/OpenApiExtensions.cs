using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Extensions.OpenApi;

public static class OpenApiExtensions
{
    public static IServiceCollection AddOpenApiDocumentation(this IServiceCollection services, Action<OpenApiSettings> configure)
    {
        var settings = new OpenApiSettings();
        configure(settings);

        if (string.IsNullOrWhiteSpace(settings.Name))
        {
            throw new InvalidOperationException("OpenApiSettings.Name is required for OpenAPI documentation.");
        }

        services.AddSingleton(settings);
        services.AddOpenApi(Configure);

        void Configure(OpenApiOptions options) => ConfigureOpenApiOptions(options, settings);

        return services;
    }

    public static WebApplication UseOpenApiDocumentation(this WebApplication app, Action<IEndpointConventionBuilder>? configure = null)
    {
        var builder = app.MapOpenApi().AllowAnonymous();
        configure?.Invoke(builder);

        return app;
    }

    private static void ConfigureOpenApiOptions(OpenApiOptions options, OpenApiSettings settings)
    {
        options.AddDocumentTransformer(TransformDocument);

        Task TransformDocument(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            SetDocumentInfo(document, settings);
            return Task.CompletedTask;
        }

        // Add security schemes for authentication (Bearer + OAuth2)
        options.AddDocumentTransformer<OpenApiSecurityTransformer>();
        // Add global Problem Details responses
        options.AddDocumentTransformer<OpenApiProblemDetailsTransformer>();
        options.AddOperationTransformer<OpenApiProblemDetailsTransformer>();

        settings.ConfigureOptions?.Invoke(options);
    }

    private static void SetDocumentInfo(OpenApiDocument document, OpenApiSettings settings)
    {
        document.Info = new()
        {
            Title = settings.Name,
            Version = settings.Version,
            Description = settings.Description
        };
    }
}
