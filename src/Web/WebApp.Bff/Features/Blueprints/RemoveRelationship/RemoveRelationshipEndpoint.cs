using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.RemoveRelationship;

internal static class RemoveRelationshipEndpoint
{
    public static async Task<IResult> HandleAsync(
        Guid id,
        string schemaName,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RemoveRelationshipCommand(id, schemaName), cancellationToken);

        return result.ToEndpointResult(context);
    }
}