using Auth0.AspNetCore.Authentication;
using Dilcore.WebApp.Constants;
using Dilcore.WebApp.Helpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Dilcore.WebApp.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication ConfigureWebApp(this WebApplication app)
    {
        app.UseForwardedHeaders();
        UseForwardedProtoScheme(app);
        UseExceptionHandling(app);

        app.UseHttpsRedirection();
        app.UseAntiforgery();
        app.MapStaticAssets();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseAuth0AuthenticationEndpoints();
        MapInteractiveComponents(app);

        return app;
    }

    private static void UseForwardedProtoScheme(WebApplication app)
    {
        app.Use(ApplyForwardedHttpsSchemeAsync);
    }

    private static async Task ApplyForwardedHttpsSchemeAsync(HttpContext context, RequestDelegate next)
    {
        ApplyForwardedHttpsScheme(context);
        await next(context);
    }

    private static void ApplyForwardedHttpsScheme(HttpContext context)
    {
        if (context.Request.Headers.ContainsKey("X-Forwarded-Proto"))
        {
            context.Request.Scheme = "https";
        }
    }

    private static void UseExceptionHandling(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            return;
        }

        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    private static void MapInteractiveComponents(WebApplication app)
    {
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();
    }

    public static WebApplication UseAuth0AuthenticationEndpoints(this WebApplication app)
    {
        MapLoginEndpoint(app);
        MapLogoutEndpoint(app);
        return app;
    }

    private static void MapLoginEndpoint(WebApplication app)
    {
        app.MapGet(IdentityRouteConstants.Login, ChallengeLoginAsync);
    }

    private static async Task ChallengeLoginAsync(HttpContext httpContext, string returnUrl = "/")
    {
        var redirectUri = NormalizeReturnUrl(returnUrl);
        var authenticationProperties = new LoginAuthenticationPropertiesBuilder()
            .WithRedirectUri(redirectUri)
            .Build();

        await httpContext.ChallengeAsync(Auth0Constants.AuthenticationScheme, authenticationProperties);
    }

    private static string NormalizeReturnUrl(string returnUrl)
    {
        if (!UrlHelper.IsLocalUrl(returnUrl))
        {
            return "/";
        }

        return NormalizeTildeReturnUrl(returnUrl);
    }

    private static string NormalizeTildeReturnUrl(string returnUrl)
    {
        if (!returnUrl.StartsWith("~/"))
        {
            return returnUrl;
        }

        return "/" + returnUrl.Substring(2);
    }

    private static void MapLogoutEndpoint(WebApplication app)
    {
        app.MapGet(IdentityRouteConstants.Logout, SignOutAsync);
    }

    private static async Task SignOutAsync(HttpContext httpContext)
    {
        var authenticationProperties = new LogoutAuthenticationPropertiesBuilder()
            .WithRedirectUri("/")
            .Build();

        await httpContext.SignOutAsync(Auth0Constants.AuthenticationScheme, authenticationProperties);
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
