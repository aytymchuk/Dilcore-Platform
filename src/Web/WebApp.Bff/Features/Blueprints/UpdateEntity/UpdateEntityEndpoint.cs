using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;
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
        var body = await ReadAsync(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var result = await sender.Send(new UpdateEntityCommand(id, body.Value), cancellationToken);

        return result.ToEndpointResult(context);
    }

    // A null in the place of a field cannot be passed on, so the whole request is refused.
    private static async Task<Result<UpdateEntityRequest>> ReadAsync(HttpContext context)
    {
        var body = await RequestBody.ReadAsync<UpdateEntityRequest>(context);
        var hasGap = body.IsSuccess && EntityFieldRequest.HasGap(body.Value.Fields);
        if (hasGap)
        {
            return Result.Fail<UpdateEntityRequest>(BffErrors.UnreadableRequest());
        }

        return body;
    }
}