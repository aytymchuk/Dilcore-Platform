using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Identity.Register;

internal static class RegisterEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadAsync<RegisterRequest>(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var result = await sender.Send(new RegisterCommand(body.Value), cancellationToken);

        return result.ToEndpointResult(context);
    }
}