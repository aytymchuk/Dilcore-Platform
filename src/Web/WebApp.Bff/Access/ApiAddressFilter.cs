using Dilcore.WebApp.Bff.Errors;
using Dilcore.WebApp.Bff.Settings;

namespace Dilcore.WebApp.Bff.Access;

/// <summary>Answers 503 while the address of the Platform API is not set.</summary>
internal sealed class ApiAddressFilter(PlatformApiSettings settings) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (settings.BaseUrl is null)
        {
            return BffProblems.Create(context.HttpContext, BffErrors.NotSetUp());
        }

        return await next(context);
    }
}