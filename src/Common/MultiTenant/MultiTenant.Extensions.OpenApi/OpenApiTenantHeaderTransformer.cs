using Dilcore.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Routing;
using Microsoft.OpenApi;

namespace Dilcore.MultiTenant.Extensions.OpenApi;

/// <summary>
/// OpenAPI operation transformer that conditionally adds the x-tenant header parameter
/// only to endpoints that have the RequireMultiTenantAttribute metadata.
/// </summary>
public sealed class OpenApiTenantHeaderTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (ShouldSkipTenantHeader(context) || HasTenantHeader(operation))
        {
            return Task.CompletedTask;
        }

        operation.Parameters ??= [];
        operation.Parameters.Add(CreateTenantParameter());
        return Task.CompletedTask;
    }

    private static bool ShouldSkipTenantHeader(OpenApiOperationTransformerContext context)
    {
        return context.Description.ActionDescriptor.EndpointMetadata
            .OfType<IExcludeFromMultiTenantResolutionMetadata>()
            .Any();
    }

    private static bool HasTenantHeader(OpenApiOperation operation)
    {
        operation.Parameters ??= [];
        return operation.Parameters.Any(parameter =>
            parameter.Name == TenantConstants.HeaderName &&
            parameter.In == ParameterLocation.Header);
    }

    private static OpenApiParameter CreateTenantParameter()
    {
        return new OpenApiParameter
        {
            Name = TenantConstants.HeaderName,
            In = ParameterLocation.Header,
            Required = true,
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String
            },
            Description = "Tenant identifier for multi-tenant operations"
        };
    }
}
