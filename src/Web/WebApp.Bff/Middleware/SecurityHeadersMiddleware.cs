using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Middleware;

internal static class SecurityHeadersMiddleware
{
    public static Task ApplyAsync(HttpContext context, RequestDelegate next)
    {
        // Added as the response starts, so that they survive a response that is cleared and rewritten.
        context.Response.OnStarting(AddHeadersAsync, context);

        return next(context);
    }

    private static Task AddHeadersAsync(object state)
    {
        var headers = ((HttpContext)state).Response.Headers;
        headers.ContentSecurityPolicy = SecurityHeaderConstants.ContentSecurityPolicy;
        headers.XContentTypeOptions = SecurityHeaderConstants.NoSniff;
        headers[SecurityHeaderConstants.ReferrerPolicyHeader] = SecurityHeaderConstants.ReferrerPolicy;

        return Task.CompletedTask;
    }
}