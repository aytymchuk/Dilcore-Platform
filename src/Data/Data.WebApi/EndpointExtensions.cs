using System.Net.Mime;
using System.Text;
using Dilcore.Authentication.Abstractions;
using Dilcore.Authentication.Http.Extensions;
using Dilcore.Data.Core.Features.Records.Commands.Create;
using Dilcore.Results.Extensions.Api;
using MediatR;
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
        var records = endpoints.MapGroup("/data")
            .WithTags("Data")
            .RequireAuthorization();

        MapCreateEndpoint(records);
    }

    private static void MapCreateEndpoint(RouteGroupBuilder records)
    {
        records.MapPost("/{entitySchemaName}", CreateAsync)
            .WithName("CreateRecord")
            .RequirePermission(Permissions.WorkspaceDataWrite)
            .Accepts<object>(MediaTypeNames.Application.Json)
            .Produces<object>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    // The body is read as text: the fields are those of the entity, not of a type known here.
    private static async Task<IResult> CreateAsync(
        string entitySchemaName,
        HttpRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(ct);

        var result = await mediator.Send(new CreateRecordCommand(entitySchemaName, body), ct);
        return result.ToMinimalApiResult(Created);
    }

    private static IResult Created(CreatedRecord record) => new CreatedRecordResult(record);
}