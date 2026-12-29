using System.Diagnostics;
using Dilcore.Results.Abstractions;

namespace Dilcore.WebApp.Bff.Errors;

/// <summary>Every refusal and failure of the BFF, in the problem details format.</summary>
internal static class BffProblems
{
    private const string TraceIdKey = "traceId";
    private const string ErrorsKey = "errors";
    private const string BlockersKey = "blockers";

    public static IResult Create(HttpContext context, BffError error)
    {
        return TypedResults.Problem(
            statusCode: error.StatusCode,
            detail: error.Detail,
            type: ProblemDetailsHelper.BuildTypeUri(error.Code),
            extensions: Extensions(context, error));
    }

    private static Dictionary<string, object?> Extensions(HttpContext context, BffError error)
    {
        var extensions = new Dictionary<string, object?>
        {
            [ProblemDetailsConstants.ErrorCodeKey] = error.Code,
            [TraceIdKey] = error.TraceId ?? Activity.Current?.Id ?? context.TraceIdentifier
        };
        if (error.FieldErrors is { } fieldErrors)
        {
            extensions[ErrorsKey] = fieldErrors;
        }

        if (error.Blockers is { } blockers)
        {
            extensions[BlockersKey] = blockers;
        }

        return extensions;
    }
}