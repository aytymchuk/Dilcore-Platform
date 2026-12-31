using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Dilcore.Data.WebApi;

/// <summary>
/// HTTP endpoints for the Data module.
/// </summary>
public static class EndpointExtensions
{
    /// <summary>
    /// Maps all Data module endpoints under <c>/data</c>.
    /// </summary>
    public static void MapDataEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/data")
            .WithTags("Data")
            .RequireAuthorization();
    }
}