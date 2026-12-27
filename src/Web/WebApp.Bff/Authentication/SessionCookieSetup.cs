using Dilcore.WebApp.Bff.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Dilcore.WebApp.Bff.Authentication;

internal static class SessionCookieSetup
{
    public static void Configure(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = AuthenticationConstants.SessionCookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = RouteConstants.Home;

        options.ExpireTimeSpan = AuthenticationConstants.SessionLifetime;
        options.SlidingExpiration = false;

        options.Events.OnRedirectToLogin = ReturnUnauthorizedAsync;
    }

    public static void UseStore(CookieAuthenticationOptions options, EncryptedTicketStore store)
    {
        options.SessionStore = store;
        options.Events.OnValidatePrincipal = RefreshTokensAsync;
    }

    private static Task ReturnUnauthorizedAsync(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    private static Task RefreshTokensAsync(CookieValidatePrincipalContext context)
    {
        var refresher = context.HttpContext.RequestServices.GetRequiredService<SessionTokenRefresher>();

        return refresher.ValidateAsync(context);
    }
}