using System.Diagnostics;
using Dilcore.Extensions.OpenApi.Abstractions;
using Dilcore.Results.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace Dilcore.WebApi.Extensions;

/// <summary>
/// Extension methods for configuring Problem Details support.
/// </summary>
public static class ProblemDetailsExtensions
{
    /// <summary>
    /// Adds Problem Details services with custom configuration for RFC 9457 compliance.
    /// </summary>
    public static IServiceCollection AddProblemDetailsServices(this IServiceCollection services)
    {
        services.AddProblemDetails(ConfigureProblemDetails);

        return services;
    }

    private static void ConfigureProblemDetails(ProblemDetailsOptions options)
    {
        options.CustomizeProblemDetails = CustomizeProblemDetails;
    }

    private static void CustomizeProblemDetails(ProblemDetailsContext context)
    {
        AddTraceAndTimestamp(context);
        SetInstanceIfMissing(context);
        SetTypeIfMissing(context.ProblemDetails);
        EnsureBadRequestErrorCode(context.ProblemDetails);
        EnsureForbiddenErrorCode(context.ProblemDetails);
    }

    private static void AddTraceAndTimestamp(ProblemDetailsContext context)
    {
        context.ProblemDetails.Extensions[OpenApiProblemDetailsFields.TraceId] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Extensions[OpenApiProblemDetailsFields.Timestamp] = DateTimeOffset.UtcNow;
    }

    private static void SetInstanceIfMissing(ProblemDetailsContext context)
    {
        context.ProblemDetails.Instance ??=
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
    }

    private static void SetTypeIfMissing(ProblemDetails problemDetails)
    {
        if (!string.IsNullOrEmpty(problemDetails.Type))
        {
            return;
        }

        problemDetails.Type = ResolveTypeUri(problemDetails.Status);
    }

    private static string ResolveTypeUri(int? status)
    {
        return status switch
        {
            StatusCodes.Status400BadRequest => $"{ProblemDetailsConstants.TypeBaseUri}/bad-request",
            StatusCodes.Status401Unauthorized => $"{ProblemDetailsConstants.TypeBaseUri}/unauthorized",
            StatusCodes.Status403Forbidden => $"{ProblemDetailsConstants.TypeBaseUri}/forbidden",
            StatusCodes.Status404NotFound => $"{ProblemDetailsConstants.TypeBaseUri}/not-found",
            StatusCodes.Status409Conflict => $"{ProblemDetailsConstants.TypeBaseUri}/conflict",
            StatusCodes.Status422UnprocessableEntity => $"{ProblemDetailsConstants.TypeBaseUri}/validation-error",
            StatusCodes.Status500InternalServerError => $"{ProblemDetailsConstants.TypeBaseUri}/internal-error",
            StatusCodes.Status501NotImplemented => $"{ProblemDetailsConstants.TypeBaseUri}/not-implemented",
            _ => $"{ProblemDetailsConstants.TypeBaseUri}/error"
        };
    }

    private static void EnsureBadRequestErrorCode(ProblemDetails problemDetails)
    {
        if (!IsBadRequestMissingErrorCode(problemDetails))
        {
            return;
        }

        problemDetails.Extensions[OpenApiProblemDetailsFields.ErrorCode] =
            ProblemDetailsConstants.InvalidRequest;
        NormalizeBadRequestTitle(problemDetails);
    }

    // A failed authorization policy answers with an empty 403.
    private static void EnsureForbiddenErrorCode(ProblemDetails problemDetails)
    {
        if (problemDetails.Status == StatusCodes.Status403Forbidden)
        {
            problemDetails.Extensions.TryAdd(OpenApiProblemDetailsFields.ErrorCode, ProblemDetailsConstants.Forbidden);
        }
    }

    private static bool IsBadRequestMissingErrorCode(ProblemDetails problemDetails)
    {
        var isBadRequest = problemDetails.Status == StatusCodes.Status400BadRequest;
        var missingErrorCode = !problemDetails.Extensions.ContainsKey(OpenApiProblemDetailsFields.ErrorCode);
        return isBadRequest && missingErrorCode;
    }

    private static void NormalizeBadRequestTitle(ProblemDetails problemDetails)
    {
        if (problemDetails.Title == "Bad Request")
        {
            problemDetails.Title = "Invalid Request";
        }
    }
}