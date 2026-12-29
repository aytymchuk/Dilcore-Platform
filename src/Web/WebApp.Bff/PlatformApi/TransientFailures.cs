using System.Net;
using Polly;

namespace Dilcore.WebApp.Bff.PlatformApi;

/// <summary>
/// Tells a failure that may be gone a moment later from one that will not be. Only a read is worth
/// repeating: a command may have been done although its answer was lost.
/// </summary>
internal static class TransientFailures
{
    public static bool CanRepeat(HttpRequestMessage request)
    {
        var isRead = request.Method == HttpMethod.Get || request.Method == HttpMethod.Head;

        // A body is streamed from the browser, so it can be sent only once. An empty one is no body.
        var hasBody = request.Content is { Headers.ContentLength: not 0 };

        return isRead && !hasBody;
    }

    public static bool IsFailure(Outcome<HttpResponseMessage> outcome)
    {
        if (outcome.Exception is { } exception)
        {
            return exception is HttpRequestException;
        }

        return outcome.Result?.StatusCode >= HttpStatusCode.InternalServerError;
    }

    // 408 and 504 are left out: by then the API has been waited for long enough.
    public static bool IsPassing(Outcome<HttpResponseMessage> outcome)
    {
        if (outcome.Exception is { } exception)
        {
            return exception is HttpRequestException;
        }

        return outcome.Result?.StatusCode is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable;
    }
}