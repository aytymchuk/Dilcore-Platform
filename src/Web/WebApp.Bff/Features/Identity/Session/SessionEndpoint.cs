using MediatR;

namespace Dilcore.WebApp.Bff.Features.Identity.Session;

internal static class SessionEndpoint
{
    public static async Task<IResult> HandleAsync(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSessionQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : TypedResults.Unauthorized();
    }
}