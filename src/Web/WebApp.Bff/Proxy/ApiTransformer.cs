using System.Net.Http.Headers;
using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Net.Http.Headers;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>Swaps what the browser sent for the session's token, and keeps the API's cookies here.</summary>
internal sealed class ApiTransformer(string pathPrefix) : HttpTransformer
{
    private static readonly string[] ResponseHeadersToDrop =
    [
        HeaderNames.SetCookie,
        HeaderNames.CacheControl,
        HeaderNames.ContentSecurityPolicy,
        HeaderNames.StrictTransportSecurity,
        HeaderNames.XContentTypeOptions,
        SecurityHeaderConstants.ReferrerPolicyHeader,

        // These describe the API, which the browser is not told about.
        HeaderNames.Location,
        HeaderNames.Server,
        HeaderNames.XPoweredBy
    ];

    public override async ValueTask TransformRequestAsync(
        HttpContext httpContext,
        HttpRequestMessage proxyRequest,
        string destinationPrefix,
        CancellationToken cancellationToken)
    {
        await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);

        // Before the token is added, so that the browser cannot have it removed.
        RemoveHopHeaders(proxyRequest, httpContext.Request.Headers.Connection);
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
        var shouldCopyBody = await base.TransformResponseAsync(httpContext, proxyResponse, cancellationToken);
        RemoveHopHeaders(httpContext.Response.Headers, proxyResponse);

        return shouldCopyBody;
    }

    private Uri Destination(HttpRequest request, string destinationPrefix)
    {
        request.Path.StartsWithSegments(pathPrefix, out var path);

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

    // What Connection names belongs to one hop, and the forwarder only knows the standard names.
    private static void RemoveHopHeaders(HttpRequestMessage request, IEnumerable<string?> connection)
    {
        var names = HopHeaderNames(connection);
        RemovePresent(request.Headers, names);

        if (request.Content is { } content)
        {
            RemovePresent(content.Headers, names);
        }
    }

    private static void RemoveHopHeaders(IHeaderDictionary headers, HttpResponseMessage? response)
    {
        foreach (var name in HopHeaderNames(response?.Headers.Connection ?? Enumerable.Empty<string>()))
        {
            headers.Remove(name);
        }
    }

    // Removing a name that a collection cannot hold throws, so only what it does hold is removed.
    private static void RemovePresent(HttpHeaders headers, IReadOnlySet<string> names)
    {
        var present = headers.Select(Name).Where(names.Contains).ToArray();
        foreach (var name in present)
        {
            headers.Remove(name);
        }
    }

    private static HashSet<string> HopHeaderNames(IEnumerable<string?> connection)
    {
        var names = string.Join(',', connection)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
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

        var crossOrigin = response.Headers.Select(Name).Where(IsCrossOriginHeader);
        foreach (var name in ResponseHeadersToDrop.Concat(crossOrigin).ToArray())
        {
            response.Headers.Remove(name);
        }
    }

    private static bool IsCrossOriginHeader(string name) =>
        name.StartsWith(ProxyConstants.CrossOriginHeaderPrefix, StringComparison.OrdinalIgnoreCase);

    private static string Name(KeyValuePair<string, IEnumerable<string>> header) => header.Key;

    private static bool IsForwardedHeader(string name) =>
        name.StartsWith(ProxyConstants.ForwardedHeaderPrefix, StringComparison.OrdinalIgnoreCase);
}