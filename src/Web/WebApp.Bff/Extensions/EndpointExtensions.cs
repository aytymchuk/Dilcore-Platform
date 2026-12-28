using Dilcore.WebApp.Bff.Access;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Features.Identity.Login;
using Dilcore.WebApp.Bff.Features.Identity.Logout;
using Dilcore.WebApp.Bff.Features.Identity.Session;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class EndpointExtensions
{
    public static void MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(RouteConstants.Login, LoginEndpoint.HandleAsync)
            .AddEndpointFilter(new SpaOnlyFilter(SpaRequestRules.IsAppOrDirectNavigation));

        endpoints.MapGet(RouteConstants.Logout, LogoutEndpoint.HandleAsync)
            .AddEndpointFilter(new SpaOnlyFilter(SpaRequestRules.IsAppNavigation));

        endpoints.MapGet(RouteConstants.Session, SessionEndpoint.HandleAsync)
            .AddEndpointFilter(new SpaOnlyFilter(SpaRequestRules.IsAppFetch));
    }
}