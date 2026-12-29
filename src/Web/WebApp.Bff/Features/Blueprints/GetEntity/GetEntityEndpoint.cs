using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

internal static class GetEntityEndpoint
{
    public static async Task<IResult> HandleAsync(
        Guid id,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetEntityQuery(id), cancellationToken);

        return result.ToEndpointResult(context);
    }
}