using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListBases;

internal static class ListBasesEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListBasesQuery(), cancellationToken);

        return result.ToEndpointResult(context);
    }
}