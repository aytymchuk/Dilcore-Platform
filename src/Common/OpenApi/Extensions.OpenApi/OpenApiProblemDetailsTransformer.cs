using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dilcore.Extensions.OpenApi;

/// <summary>
///     OpenAPI transformer that adds standard Problem Details responses and schema.
///     Implements both Document and Operation transformers to handle components and operation responses respectively.
/// </summary>
internal sealed class OpenApiProblemDetailsTransformer : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    private const string ProblemDetailsSchemaId = "ProblemDetails";

    // Document transformer runs first
    public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        InitializeDocumentComponents(document);

        // Ensure "ProblemDetails" schema is generated and added to Components
        var schema = await context.GetOrCreateSchemaAsync(typeof(ProblemDetails), null, cancellationToken);
        document.Components!.Schemas![ProblemDetailsSchemaId] = schema;

        if (schema is OpenApiSchema openApiSchema)
        {
            CustomizeProblemDetailsSchema(openApiSchema);
        }
    }

    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        // Ensure Responses is initialized to avoid null-forgiving usage
        operation.Responses ??= new OpenApiResponses();

        // Retrieve the reference schema again to use in responses (or just get the reference object)
        var problemDetailsSchema = await context.GetOrCreateSchemaAsync(typeof(ProblemDetails), null, cancellationToken);

        AddDefaultErrorResponse(operation, problemDetailsSchema);
        AddAuthenticationErrorResponses(operation, context, problemDetailsSchema);
    }

    private static void InitializeDocumentComponents(OpenApiDocument document)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
    }

    private static void CustomizeProblemDetailsSchema(OpenApiSchema schema)
    {
        schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
        AddSchemaPropertyIfMissing(schema, OpenApiProblemDetailsFields.TraceId, CreateTraceIdSchema());
        AddSchemaPropertyIfMissing(schema, OpenApiProblemDetailsFields.ErrorCode, CreateErrorCodeSchema());
        AddSchemaPropertyIfMissing(schema, OpenApiProblemDetailsFields.Timestamp, CreateTimestampSchema());
    }

    private static void AddSchemaPropertyIfMissing(OpenApiSchema schema, string propertyName, OpenApiSchema propertySchema)
    {
        if (schema.Properties!.ContainsKey(propertyName))
        {
            return;
        }

        schema.Properties.Add(propertyName, propertySchema);
    }

    private static OpenApiSchema CreateTraceIdSchema()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Description = "The trace ID for the request."
        };
    }

    private static OpenApiSchema CreateErrorCodeSchema()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Description = "A specific application error code."
        };
    }

    private static OpenApiSchema CreateTimestampSchema()
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            Format = "date-time",
            Description = "The timestamp when the problem occurred in ISO 8601 format."
        };
    }

    private static void AddDefaultErrorResponse(OpenApiOperation operation, IOpenApiSchema problemDetailsSchema)
    {
        if (operation.Responses!.ContainsKey("default"))
        {
            return;
        }

        operation.Responses.Add("default", CreateProblemDetailsResponse("Unexpected error occurred.", problemDetailsSchema));
    }

    private static void AddAuthenticationErrorResponses(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        IOpenApiSchema problemDetailsSchema)
    {
        var isAnonymous = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<AllowAnonymousAttribute>()
            .Any();

        if (isAnonymous)
        {
            return;
        }

        AddUnauthorizedResponse(operation, problemDetailsSchema);
        AddForbiddenResponse(operation, problemDetailsSchema);
    }

    private static void AddUnauthorizedResponse(OpenApiOperation operation, IOpenApiSchema problemDetailsSchema)
    {
        if (operation.Responses!.ContainsKey("401"))
        {
            return;
        }

        operation.Responses.Add("401", CreateProblemDetailsResponse("Unauthorized - Authentication is required.", problemDetailsSchema));
    }

    private static void AddForbiddenResponse(OpenApiOperation operation, IOpenApiSchema problemDetailsSchema)
    {
        if (operation.Responses!.ContainsKey("403"))
        {
            return;
        }

        operation.Responses.Add("403", CreateProblemDetailsResponse("Forbidden - User does not have necessary permissions.", problemDetailsSchema));
    }

    private static OpenApiResponse CreateProblemDetailsResponse(string description, IOpenApiSchema schema)
    {
        return new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [OpenApiProblemDetailsConstants.ContentType] = new()
                {
                    Schema = schema as OpenApiSchema ?? new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Description = "Problem Details"
                    }
                }
            }
        };
    }
}
