using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Tenancy.ListWorkspaces;

internal static class ListWorkspacesEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListWorkspacesQuery(), cancellationToken);

        return result.ToEndpointResult(context);
    }
}