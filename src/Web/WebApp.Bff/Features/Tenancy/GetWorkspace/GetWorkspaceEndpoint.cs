using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Tenancy.GetWorkspace;

internal static class GetWorkspaceEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWorkspaceQuery(), cancellationToken);

        return result.ToEndpointResult(context);
    }
}