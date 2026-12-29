using System.Text.RegularExpressions;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Errors;

namespace Dilcore.WebApp.Bff.Access;

/// <summary>The name in the address goes into a header, which holds only printable ASCII.</summary>
internal sealed partial class WorkspaceNameFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var name = context.HttpContext.GetRouteValue(RouteConstants.WorkspaceParameter) as string;
        if (PrintableAscii().IsMatch(name ?? string.Empty))
        {
            return await next(context);
        }

        return BffProblems.Create(context.HttpContext, BffErrors.UnknownWorkspace());
    }

    [GeneratedRegex(@"^[\x20-\x7e]+\z")]
    private static partial Regex PrintableAscii();
}