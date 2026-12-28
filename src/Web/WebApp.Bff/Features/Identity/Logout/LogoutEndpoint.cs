using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Dilcore.WebApp.Bff.Features.Identity.Logout;

internal static class LogoutEndpoint
{
    public static async Task<IResult> HandleAsync(HttpContext context, ClerkClientSettings settings)
    {
        if (settings.LacksClient)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return TypedResults.Redirect(RouteConstants.Home);
        }

        var properties = new AuthenticationProperties { RedirectUri = RouteConstants.Home };
        string[] schemes =
        [
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme
        ];

        return TypedResults.SignOut(properties, schemes);
    }
}