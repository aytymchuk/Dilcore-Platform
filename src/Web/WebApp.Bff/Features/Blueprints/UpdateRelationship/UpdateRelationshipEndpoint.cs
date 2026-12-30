using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateRelationship;

internal static class UpdateRelationshipEndpoint
{
    public static async Task<IResult> HandleAsync(
        Guid id,
        string schemaName,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadAsync<UpdateRelationshipRequest>(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var command = new UpdateRelationshipCommand(id, schemaName, body.Value);
        var result = await sender.Send(command, cancellationToken);

        return result.ToEndpointResult(context);
    }
}