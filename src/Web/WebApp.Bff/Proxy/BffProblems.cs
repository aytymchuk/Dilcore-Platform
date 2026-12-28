using System.Diagnostics;
using Dilcore.Results.Abstractions;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>The answers of the proxy itself, in the same problem details format as the API.</summary>
internal static class BffProblems
{
    private const string TraceIdKey = "traceId";

    public static Task WriteAsync(HttpContext context, int statusCode, string code, string detail)
    {
        var problem = TypedResults.Problem(
            statusCode: statusCode,
            detail: detail,
            type: ProblemDetailsHelper.BuildTypeUri(code),
            extensions: Extensions(context, code));

        return problem.ExecuteAsync(context);
    }

    private static Dictionary<string, object?> Extensions(HttpContext context, string code)
    {
        return new Dictionary<string, object?>
        {
            [ProblemDetailsConstants.ErrorCodeKey] = code,
            [TraceIdKey] = Activity.Current?.Id ?? context.TraceIdentifier
        };
    }
}