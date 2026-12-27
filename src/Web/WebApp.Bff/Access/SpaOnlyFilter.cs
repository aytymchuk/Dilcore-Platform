namespace Dilcore.WebApp.Bff.Access;

/// <summary>Refuses requests the React app could not have sent, and keeps the answers out of caches.</summary>
internal sealed class SpaOnlyFilter(Func<HttpRequest, bool> isAllowed) : IEndpointFilter
{
    private const string NoStore = "no-store";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = NoStore;
        if (!isAllowed(context.HttpContext.Request))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return await next(context);
    }
}