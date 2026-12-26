using Dilcore.CorrelationId.Abstractions;
using Microsoft.OpenApi;

namespace Dilcore.CorrelationId.Extensions.OpenApi;

/// <summary>
/// OpenAPI operation transformer that adds the x-correlation-id header parameter
/// to all endpoints for request tracking and distributed tracing.
/// </summary>
public sealed class OpenApiCorrelationIdHeaderTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        operation.Parameters ??= [];
        if (HasCorrelationHeader(operation))
        {
            return Task.CompletedTask;
        }

        operation.Parameters.Add(CreateCorrelationParameter());
        return Task.CompletedTask;
    }

    private static bool HasCorrelationHeader(OpenApiOperation operation)
    {
        return operation.Parameters!.Any(parameter =>
            parameter.Name == CorrelationIdConstants.HeaderName &&
            parameter.In == ParameterLocation.Header);
    }

    private static OpenApiParameter CreateCorrelationParameter()
    {
        return new OpenApiParameter
        {
            Name = CorrelationIdConstants.HeaderName,
            In = ParameterLocation.Header,
            Required = false,
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uuid"
            },
            Description = "Correlation identifier for request tracking and distributed tracing. If not provided, a new GUID will be generated."
        };
    }
}
