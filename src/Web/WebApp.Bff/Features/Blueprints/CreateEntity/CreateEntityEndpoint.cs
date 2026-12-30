using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

internal static class CreateEntityEndpoint
{
    public static async Task<IResult> HandleAsync(
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var body = await ReadAsync(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var result = await sender.Send(new CreateEntityCommand(body.Value), cancellationToken);

        return result.ToEndpointResult(context);
    }

    // A null in the place of a relationship cannot be passed on, so the whole request is refused.
    private static async Task<Result<CreateEntityRequest>> ReadAsync(HttpContext context)
    {
        var body = await RequestBody.ReadAsync<CreateEntityRequest>(context);
        var hasGap = body.IsSuccess && body.Value.HasGap();
        if (hasGap)
        {
            return Result.Fail<CreateEntityRequest>(BffErrors.UnreadableRequest());
        }

        return body;
    }
}