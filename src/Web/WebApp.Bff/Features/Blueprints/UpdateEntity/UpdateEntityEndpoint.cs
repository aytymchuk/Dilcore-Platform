using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateEntity;

internal static class UpdateEntityEndpoint
{
    public static async Task<IResult> HandleAsync(
        Guid id,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadAsync<UpdateEntityRequest>(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var result = await sender.Send(new UpdateEntityCommand(id, body.Value), cancellationToken);

        return result.ToEndpointResult(context);
    }
}