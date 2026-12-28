using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Middleware;

internal static class SecurityHeadersMiddleware
{
    public static Task ApplyAsync(HttpContext context, RequestDelegate next)
    {
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy = SecurityHeaderConstants.ContentSecurityPolicy;
        headers.XContentTypeOptions = SecurityHeaderConstants.NoSniff;
        headers[SecurityHeaderConstants.ReferrerPolicyHeader] = SecurityHeaderConstants.ReferrerPolicy;

        return next(context);
    }
}