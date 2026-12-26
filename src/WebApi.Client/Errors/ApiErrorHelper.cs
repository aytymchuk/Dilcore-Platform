using System.Net;
using System.Text.Json;
using Dilcore.Results.Abstractions;

namespace Dilcore.WebApi.Client.Errors;

/// <summary>
/// Helper class for creating ApiError instances from various exception types.
/// </summary>
internal static class ApiErrorHelper
{
    private static readonly JsonSerializerOptions ProblemDetailsJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Parses an ApiException and extracts ProblemDetails information.
    /// </summary>
    public static Task<ApiError> ParseApiExceptionAsync(ApiException apiException)
    {
        var parsed = TryParseProblemDetails(apiException);
        if (parsed is not null)
        {
            return Task.FromResult(parsed);
        }

        return Task.FromResult(ApiError.FromStatusCode((int)apiException.StatusCode, detail: apiException.Message));
    }

    private static ApiError? TryParseProblemDetails(ApiException apiException)
    {
        if (string.IsNullOrEmpty(apiException.Content))
        {
            return null;
        }

        try
        {
            return CreateFromProblemDetails(apiException);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ApiError? CreateFromProblemDetails(ApiException apiException)
    {
        var problemDetails = JsonSerializer.Deserialize<ProblemDetailsResponse>(
            apiException.Content!, ProblemDetailsJsonOptions);

        if (problemDetails is null)
        {
            return null;
        }

        return ApiError.FromStatusCode(
            (int)apiException.StatusCode,
            problemDetails.Title,
            problemDetails.Detail,
            problemDetails.Instance,
            problemDetails.ErrorCode,
            problemDetails.TraceId,
            problemDetails.Timestamp,
            problemDetails.Extensions);
    }

    /// <summary>
    /// Creates an ApiError for network-related errors.
    /// </summary>
    public static ApiError CreateNetworkError(HttpRequestException exception)
    {
        var message = $"A network error occurred while communicating with the API: {exception.Message}";
        if (exception.InnerException != null)
        {
            message += $" ({exception.InnerException.Message})";
        }

        return new ApiError(
            message,
            "NETWORK_ERROR",
            ErrorType.Unexpected,
            (int)HttpStatusCode.ServiceUnavailable);
    }

    /// <summary>
    /// Creates an ApiError for request cancellation.
    /// </summary>
    public static ApiError CreateCancellationError()
    {
        return new ApiError(
            "The API request was cancelled.",
            "CANCELLED",
            ErrorType.Unexpected,
            (int)HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Creates an ApiError for timeout errors.
    /// </summary>
    public static ApiError CreateTimeoutError()
    {
        return new ApiError(
            "The API request took too long to complete.",
            ProblemDetailsConstants.Timeout,
            ErrorType.Unexpected,
            (int)HttpStatusCode.RequestTimeout);
    }

    /// <summary>
    /// Creates an ApiError for unexpected errors.
    /// </summary>
    public static ApiError CreateUnexpectedError(Exception exception)
    {
        return new ApiError(
            exception.Message,
            ProblemDetailsConstants.UnexpectedError,
            ErrorType.Unexpected,
            (int)HttpStatusCode.InternalServerError);
    }
}
