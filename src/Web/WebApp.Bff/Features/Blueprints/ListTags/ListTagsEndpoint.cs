using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListTags;

internal static class ListTagsEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListTagsQuery(), cancellationToken);

        return result.ToEndpointResult(context);
    }
}