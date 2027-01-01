using System.Text;
using Dilcore.Authentication.Abstractions;
using Dilcore.Authentication.Http.Extensions;
using Dilcore.Data.Core.Features.Records.Create;
using Dilcore.Data.Core.Features.Records.Delete;
using Dilcore.Data.Core.Features.Records.Get;
using Dilcore.Data.Core.Features.Records.Update;
using Dilcore.Results.Extensions.Api;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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
        MapGetEndpoint(records);
        MapUpdateEndpoint(records);
        MapDeleteEndpoint(records);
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

    private static void MapGetEndpoint(RouteGroupBuilder records)
    {
        records.MapGet("/{entitySchemaName}/{id:guid}", GetAsync)
            .WithName("GetRecord")
            .RequirePermission(Permissions.WorkspaceDataRead)
            .Produces<object>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapUpdateEndpoint(RouteGroupBuilder records)
    {
        records.MapPatch("/{entitySchemaName}/{id:guid}", UpdateAsync)
            .WithName("UpdateRecord")
            .Accepts<object>("application/json")
            .RequirePermission(Permissions.WorkspaceDataWrite)
            .Produces<object>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static void MapDeleteEndpoint(RouteGroupBuilder records)
    {
        records.MapDelete("/{entitySchemaName}/{id:guid}", DeleteAsync)
            .WithName("DeleteRecord")
            .RequirePermission(Permissions.WorkspaceDataWrite)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    // The eTag is optional here, so that a missing one is refused as any other is.
    private static async Task<IResult> DeleteAsync(
        string entitySchemaName,
        Guid id,
        string? eTag,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteRecordCommand(entitySchemaName, id, eTag), ct);
        return result.ToMinimalApiResult(Deleted);
    }

    private static async Task<IResult> UpdateAsync(
        string entitySchemaName,
        Guid id,
        HttpRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var body = await RecordBody.ReadAsync(request, ct);
        if (body.IsFailed)
        {
            return body.ToMinimalApiResult();
        }

        var result = await mediator.Send(new UpdateRecordCommand(entitySchemaName, id, body.Value), ct);
        return result.ToMinimalApiResult(Found);
    }

    private static async Task<IResult> GetAsync(
        string entitySchemaName,
        Guid id,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetRecordQuery(entitySchemaName, id), ct);
        return result.ToMinimalApiResult(Found);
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

    private static IResult Deleted(Guid id) => Microsoft.AspNetCore.Http.Results.NoContent();

    private static IResult Created(CreatedRecord record) => new CreatedRecordResult(record);

    // The record is written by Newtonsoft.Json, which made it.
    private static IResult Found(JObject record) =>
        Microsoft.AspNetCore.Http.Results.Text(record.ToString(Formatting.None), "application/json", Encoding.UTF8);
}