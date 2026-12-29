using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Tenancy.CreateWorkspace;

internal static class CreateWorkspaceEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadAsync<CreateWorkspaceRequest>(context);
        if (body.IsFailed)
        {
            return body.ToEndpointResult(context);
        }

        var result = await sender.Send(new CreateWorkspaceCommand(body.Value), cancellationToken);

        return result.ToEndpointResult(context);
    }
}