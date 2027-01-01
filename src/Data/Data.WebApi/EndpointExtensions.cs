using Dilcore.Authentication.Abstractions;
using Dilcore.Authentication.Http.Extensions;
using Dilcore.Data.Core.Features.Records.Create;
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
            .Accepts<object>("application/json")
            .RequirePermission(Permissions.WorkspaceDataWrite)
            .Produces<object>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> CreateAsync(
        string entitySchemaName,
        HttpRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var record = await RecordBody.ReadAsync(request, ct);
        if (record.IsFailed)
        {
            return record.ToMinimalApiResult();
        }

        var result = await mediator.Send(new CreateRecordCommand(entitySchemaName, record.Value), ct);
        return result.ToMinimalApiResult(Created);
    }

    private static IResult Created(CreatedRecord record) => new CreatedRecordResult(record);
}