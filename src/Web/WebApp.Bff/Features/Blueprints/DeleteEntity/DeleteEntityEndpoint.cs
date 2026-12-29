using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.DeleteEntity;

internal static class DeleteEntityEndpoint
{
    public static async Task<IResult> HandleAsync(
        Guid id,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteEntityCommand(id), cancellationToken);

        return result.ToEndpointResult(context);
    }
}