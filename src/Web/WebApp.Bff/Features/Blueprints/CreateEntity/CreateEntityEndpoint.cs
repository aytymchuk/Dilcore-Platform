using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

internal static class CreateEntityEndpoint
{
    public static async Task<IResult> HandleAsync(
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadAsync<CreateEntityRequest>(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var result = await sender.Send(new CreateEntityCommand(body.Value), cancellationToken);

        return result.ToEndpointResult(context);
    }
}