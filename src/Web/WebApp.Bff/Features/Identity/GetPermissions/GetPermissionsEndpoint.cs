using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Identity.GetPermissions;

internal static class GetPermissionsEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPermissionsQuery(), cancellationToken);

        return result.ToEndpointResult(context);
    }
}