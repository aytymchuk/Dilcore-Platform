using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Errors;
using MediatR;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

internal static class ListEntitiesEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var page = EntityPaging.ReadPage(context.Request.Query[RouteConstants.PageQuery]);
        var result = await sender.Send(new ListEntitiesQuery(page, EntityFilter.Read(context.Request.Query)), cancellationToken);

        return result.ToEndpointResult(context);
    }
}