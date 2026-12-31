using System.Net.Mime;
using System.Text;
using Dilcore.Data.Core.Features.Records.Commands.Create;
using Microsoft.AspNetCore.Http;

namespace Dilcore.Data.WebApi;

/// <summary>201 with the record as it is written, and its address.</summary>
internal class CreatedRecordResult : IResult
{
    private readonly CreatedRecord _record;

    public CreatedRecordResult(CreatedRecord record)
    {
        _record = record;
    }

    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = StatusCodes.Status201Created;
        httpContext.Response.ContentType = MediaTypeNames.Application.Json;
        httpContext.Response.Headers.Location = $"/data/{_record.EntitySchemaName}/{_record.Id:D}";

        return httpContext.Response.WriteAsync(_record.Json, Encoding.UTF8, httpContext.RequestAborted);
    }
}