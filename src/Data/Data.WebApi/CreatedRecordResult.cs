using Dilcore.Data.Core.Features.Records.Create;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace Dilcore.Data.WebApi;

/// <summary>Answers 201 with a created record and where it is.</summary>
internal sealed class CreatedRecordResult : IResult
{
    private readonly CreatedRecord _record;

    public CreatedRecordResult(CreatedRecord record)
    {
        _record = record;
    }

    public Task ExecuteAsync(HttpContext httpContext)
    {
        var response = httpContext.Response;
        response.StatusCode = StatusCodes.Status201Created;
        response.Headers.Location = $"/data/{_record.EntitySchemaName}/{_record.Id:D}";
        response.ContentType = "application/json; charset=utf-8";

        return response.WriteAsync(_record.Body.ToString(Formatting.None));
    }
}