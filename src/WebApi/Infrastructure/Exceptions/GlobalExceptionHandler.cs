using System.Net;
using System.Text.Json;
using Dilcore.Authentication.Abstractions.Exceptions;
using Dilcore.Extensions.OpenApi.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.Results.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Dilcore.WebApi.Infrastructure.Exceptions;

/// <summary>
/// Global exception handler that converts unhandled exceptions to Problem Details responses.
/// Implements IExceptionHandler for centralized exception processing.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, errorCode, title) = MapException(exception);
        LogExceptionOccurred(exception, errorCode, exception.Message);
        httpContext.Response.StatusCode = (int)statusCode;

        var problemDetails = CreateProblemDetails(exception, statusCode, errorCode, title);
        return await WriteProblemDetailsAsync(httpContext, problemDetails, exception);
    }

    /// <summary>
    /// Maps an exception to its corresponding HTTP status code, error code, and title.
    /// </summary>
    private static (HttpStatusCode StatusCode, string ErrorCode, string Title) MapException(Exception exception)
    {
        return TryMapRequestException(exception)
            ?? TryMapLookupException(exception)
            ?? TryMapRuntimeException(exception)
            ?? TryMapPlatformException(exception)
            ?? (HttpStatusCode.InternalServerError, ProblemDetailsConstants.UnexpectedError, "An unexpected error occurred");
    }

    /// <summary>
    /// Gets the exception detail message, sanitizing sensitive information in production.
    /// </summary>
    private string GetExceptionDetail(Exception exception)
    {
        if (environment.IsDevelopment())
        {
            return GetDevelopmentDetail(exception);
        }

        return GetProductionDetail(exception);
    }

    private ProblemDetails CreateProblemDetails(
        Exception exception,
        HttpStatusCode statusCode,
        string errorCode,
        string title)
    {
        var problemDetails = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = GetExceptionDetail(exception),
            Type = ProblemDetailsHelper.BuildTypeUri(errorCode)
        };

        problemDetails.Extensions[OpenApiProblemDetailsFields.ErrorCode] = errorCode;
        return problemDetails;
    }

    private ValueTask<bool> WriteProblemDetailsAsync(
        HttpContext httpContext,
        ProblemDetails problemDetails,
        Exception exception)
    {
        return problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }

    private static (HttpStatusCode StatusCode, string ErrorCode, string Title)? TryMapRequestException(Exception exception)
    {
        return exception switch
        {
            ArgumentNullException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.ValidationError, "Validation Error"),
            ArgumentException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.ValidationError, "Validation Error"),
            BadHttpRequestException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.InvalidRequest, "Invalid Request"),
            JsonException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.JsonParseError, "Invalid JSON Format"),
            FormatException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.FormatError, "Invalid Format"),
            _ => null
        };
    }

    private static (HttpStatusCode StatusCode, string ErrorCode, string Title)? TryMapLookupException(Exception exception)
    {
        return exception switch
        {
            KeyNotFoundException =>
                (HttpStatusCode.NotFound, ProblemDetailsConstants.NotFound, "Resource Not Found"),
            UnauthorizedAccessException =>
                (HttpStatusCode.Unauthorized, ProblemDetailsConstants.Unauthorized, "Unauthorized"),
            _ => null
        };
    }

    private static (HttpStatusCode StatusCode, string ErrorCode, string Title)? TryMapRuntimeException(Exception exception)
    {
        return exception switch
        {
            InvalidOperationException =>
                (HttpStatusCode.InternalServerError, ProblemDetailsConstants.UnexpectedError, "Internal Server Error"),
            NotSupportedException =>
                (HttpStatusCode.NotImplemented, ProblemDetailsConstants.NotImplemented, "Not Implemented"),
            NotImplementedException =>
                (HttpStatusCode.NotImplemented, ProblemDetailsConstants.NotImplemented, "Not Implemented"),
            OperationCanceledException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.OperationCancelled, "Operation Cancelled"),
            TimeoutException =>
                (HttpStatusCode.RequestTimeout, ProblemDetailsConstants.Timeout, "Request Timeout"),
            _ => null
        };
    }

    private static (HttpStatusCode StatusCode, string ErrorCode, string Title)? TryMapPlatformException(Exception exception)
    {
        return exception switch
        {
            TenantNotResolvedException =>
                (HttpStatusCode.BadRequest, ProblemDetailsConstants.TenantNotResolved, "Tenant Not Resolved"),
            UserNotResolvedException =>
                (HttpStatusCode.Unauthorized, ProblemDetailsConstants.UserNotResolved, "User Not Resolved"),
            ForbiddenException =>
                (HttpStatusCode.Forbidden, ProblemDetailsConstants.Forbidden, "Forbidden"),
            _ => null
        };
    }

    private static string GetDevelopmentDetail(Exception exception)
    {
        if (!ShouldAppendInnerDetail(exception))
        {
            return exception.Message;
        }

        return $"{exception.Message} Details: {exception.InnerException!.Message}";
    }

    private static bool ShouldAppendInnerDetail(Exception exception)
    {
        var isRequestParseError = exception is BadHttpRequestException or JsonException or FormatException;
        return isRequestParseError && exception.InnerException is not null;
    }

    private static string GetProductionDetail(Exception exception)
    {
        return exception switch
        {
            ArgumentException or ArgumentNullException => "Invalid request parameters.",
            KeyNotFoundException => "The requested resource was not found.",
            UnauthorizedAccessException => "You are not authorized to access this resource.",
            InvalidOperationException => "The requested operation cannot be performed.",
            NotSupportedException or NotImplementedException => "This operation is not supported.",
            OperationCanceledException => "The operation was cancelled.",
            TimeoutException => "The operation timed out.",
            _ => "An unexpected error occurred. Please try again later."
        };
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Exception occurred: {ErrorCode} - {ExceptionMessage}")]
    private partial void LogExceptionOccurred(Exception exception, string errorCode, string exceptionMessage);
}
