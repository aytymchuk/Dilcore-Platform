using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Errors;

namespace Dilcore.WebApp.Bff.Access;

/// <summary>Refuses requests the React app could not have sent, and keeps the answers out of caches.</summary>
internal sealed class SpaOnlyFilter(Func<HttpRequest, bool> isAllowed) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = CacheConstants.NoStore;
        if (isAllowed(context.HttpContext.Request))
        {
            return await next(context);
        }

        return BffProblems.Create(context.HttpContext, BffErrors.NotAllowed());
    }
}