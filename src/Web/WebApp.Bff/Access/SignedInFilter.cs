using Dilcore.WebApp.Bff.Errors;

namespace Dilcore.WebApp.Bff.Access;

/// <summary>Answers 401 without a session. It never redirects, so the app decides where to sign in.</summary>
internal sealed class SignedInFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated == true)
        {
            return await next(context);
        }

        return BffProblems.Create(context.HttpContext, BffErrors.NotSignedIn());
    }
}