using System.Net.Http.Headers;
using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Net.Http.Headers;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>Swaps what the browser sent for the session's token, and keeps the API's cookies here.</summary>
internal sealed class PlatformApiTransformer : HttpTransformer
{
    private static readonly string[] ResponseHeadersToDrop =
    [
        HeaderNames.SetCookie,
        HeaderNames.CacheControl,
        HeaderNames.ContentSecurityPolicy,
        HeaderNames.StrictTransportSecurity,
        HeaderNames.XContentTypeOptions,
        SecurityHeaderConstants.ReferrerPolicyHeader
    ];

    public override async ValueTask TransformRequestAsync(
        HttpContext httpContext,
        HttpRequestMessage proxyRequest,
        string destinationPrefix,
        CancellationToken cancellationToken)
    {
        await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);

        RemoveBrowserHeaders(proxyRequest.Headers);
        await AddTokenAsync(httpContext, proxyRequest.Headers);

        // Without it the request takes the host of the destination, which the API's ingress routes on.
        proxyRequest.Headers.Host = null;
        proxyRequest.RequestUri = Destination(httpContext.Request, destinationPrefix);
    }

    public override async ValueTask<bool> TransformResponseAsync(
        HttpContext httpContext,
        HttpResponseMessage? proxyResponse,
        CancellationToken cancellationToken)
    {
        RemoveResponseHeaders(proxyResponse);

        return await base.TransformResponseAsync(httpContext, proxyResponse, cancellationToken);
    }

    private static Uri Destination(HttpRequest request, string destinationPrefix)
    {
        request.Path.StartsWithSegments(ProxyConstants.ApiPrefix, out var path);

        return RequestUtilities.MakeDestinationAddress(destinationPrefix, path, request.QueryString);
    }

    private static void RemoveBrowserHeaders(HttpRequestHeaders headers)
    {
        headers.Remove(HeaderNames.Cookie);
        headers.Remove(HeaderNames.Authorization);
        headers.Remove(ProxyConstants.ForwardedHeader);

        var forwarded = headers.Select(Name).Where(IsForwardedHeader).ToArray();
        foreach (var name in forwarded)
        {
            headers.Remove(name);
        }
    }

    private static async Task AddTokenAsync(HttpContext context, HttpRequestHeaders headers)
    {
        var token = await context.GetTokenAsync(AuthenticationConstants.AccessToken);
        headers.Authorization = new AuthenticationHeaderValue(ProxyConstants.BearerScheme, token);
    }

    private static void RemoveResponseHeaders(HttpResponseMessage? response)
    {
        if (response is null)
        {
            return;
        }

        foreach (var name in ResponseHeadersToDrop)
        {
            response.Headers.Remove(name);
        }
    }

    private static string Name(KeyValuePair<string, IEnumerable<string>> header) => header.Key;

    private static bool IsForwardedHeader(string name) =>
        name.StartsWith(ProxyConstants.ForwardedHeaderPrefix, StringComparison.OrdinalIgnoreCase);
}