using Dilcore.WebApi.Client.Errors;
using FluentResults;

namespace Dilcore.WebApi.Client.Extensions;

/// <summary>
/// Internal helper for wrapping API calls in Result-based error handling.
/// </summary>
internal static class SafeApiInvoker
{
    /// <summary>
    /// Executes a void API call and wraps the outcome in a Result with comprehensive error handling.
    /// </summary>
    /// <param name="apiCall">The API call to execute.</param>
    /// <returns>Result indicating success or error information.</returns>
    internal static async Task<Result> InvokeAsync(Func<Task> apiCall)
    {
        try
        {
            await apiCall();
            return Result.Ok();
        }
        catch (Exception ex)
        {
            return Result.Fail(await MapExceptionAsync(ex));
        }
    }

    /// <summary>
    /// Executes an API call and wraps the result in a Result type with comprehensive error handling.
    /// </summary>
    /// <typeparam name="T">The return type of the API call.</typeparam>
    /// <param name="apiCall">The API call to execute.</param>
    /// <returns>Result containing the API response or error information.</returns>
    internal static async Task<Result<T>> InvokeAsync<T>(Func<Task<T>> apiCall)
    {
        try
        {
            var result = await apiCall();
            return Result.Ok(result);
        }
        catch (Exception ex)
        {
            return Result.Fail(await MapExceptionAsync(ex));
        }
    }

    private static async Task<ApiError> MapExceptionAsync(Exception exception)
    {
        if (exception is ApiException apiException)
        {
            return await ApiErrorHelper.ParseApiExceptionAsync(apiException);
        }

        return MapNonApiException(exception);
    }

    private static ApiError MapNonApiException(Exception exception)
    {
        if (exception is HttpRequestException httpException)
        {
            return ApiErrorHelper.CreateNetworkError(httpException);
        }

        if (exception is TaskCanceledException canceledException)
        {
            return MapCanceledException(canceledException);
        }

        return ApiErrorHelper.CreateUnexpectedError(exception);
    }

    private static ApiError MapCanceledException(TaskCanceledException exception)
    {
        // HttpClient cancels its own token when its timeout passes, and says so in the inner exception.
        var isTimeout = exception.InnerException is TimeoutException;
        var isGivenUp = !isTimeout && exception.CancellationToken.IsCancellationRequested;
        if (isGivenUp)
        {
            return ApiErrorHelper.CreateCancellationError();
        }

        return ApiErrorHelper.CreateTimeoutError();
    }
}