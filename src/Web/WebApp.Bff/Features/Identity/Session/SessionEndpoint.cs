using Dilcore.WebApp.Bff.PlatformApi;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Identity.Session;

internal static class SessionEndpoint
{
    public static async Task<IResult> HandleAsync(
        ISender sender,
        ApiWarmUp apiWarmUp,
        CancellationToken cancellationToken)
    {
        apiWarmUp.Start();
        var result = await sender.Send(new GetSessionQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : TypedResults.Unauthorized();
    }
}