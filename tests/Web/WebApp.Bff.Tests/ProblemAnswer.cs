using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A problem as the Platform API writes it, with texts that must not all reach the browser.</summary>
internal sealed record ProblemAnswer(int Status, string? Code, string Detail)
{
    public const string TraceId = "00-api-trace-01";

    public Task WriteAsync(HttpContext context)
    {
        var problem = new Dictionary<string, object?>
        {
            ["type"] = "https://api.dilcore.com/errors/sample",
            ["title"] = "Sample",
            ["status"] = Status,
            ["detail"] = Detail,
            ["instance"] = "GET /internal/path",
            ["errorCode"] = Code,
            ["traceId"] = TraceId
        };
        context.Response.StatusCode = Status;

        return context.Response.WriteAsJsonAsync(problem, options: null, "application/problem+json");
    }
}