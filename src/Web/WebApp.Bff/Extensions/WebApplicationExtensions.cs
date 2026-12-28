using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Middleware;
using Dilcore.WebApp.Bff.Proxy;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.StaticFiles;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class WebApplicationExtensions
{
    public static WebApplication ConfigureBff(this WebApplication app)
    {
        WarnWhenSignInIsOff(app);
        WarnWhenApiAddressIsMissing(app);

        MapSpa(app);
        app.MapIdentityEndpoints();
        app.MapHealthChecks(RouteConstants.Health);

        return app;
    }

    private static void WarnWhenSignInIsOff(WebApplication app)
    {
        if (app.Services.GetRequiredService<ClerkClientSettings>().HasClient)
        {
            return;
        }

        app.Logger.LogSignInDisabled();
    }

    private static void WarnWhenApiAddressIsMissing(WebApplication app)
    {
        if (app.Services.GetServices<BackendApi>().Any(LacksAddress))
        {
            app.Logger.LogApiProxyDisabled();
        }
    }

    private static bool LacksAddress(BackendApi api) => api.BaseUrl is null;

    // The launch profile of `make dev` sets the URL. Every other run serves the built React files.
    private static void MapSpa(WebApplication app)
    {
        var devServer = app.Configuration.GetSection(nameof(SpaDevServerSettings)).Get<SpaDevServerSettings>();
        if (devServer?.Url is { Length: > 0 } url)
        {
            MapSpaDevServer(app, url);
            return;
        }

        MapBuiltSpa(app);
    }

    // Vite needs inline scripts for hot reload, so it gets no security headers.
    private static void MapSpaDevServer(WebApplication app, string url)
    {
        app.UseAuthentication();
        app.MapApiProxy();
        MapUnknownRoutes(app);
        app.MapForwarder(RouteConstants.CatchAll, url);
    }

    private static void MapBuiltSpa(WebApplication app)
    {
        var files = new StaticFileOptions { OnPrepareResponse = SetCacheControl };

        app.UseHsts();
        app.Use(SecurityHeadersMiddleware.ApplyAsync);
        app.UseStaticFiles(files);
        app.UseAuthentication();

        app.MapApiProxy();
        MapUnknownRoutes(app);
        app.MapFallbackToFile(RouteConstants.IndexFile, files);
    }

    // Without these, an unknown API path would get the React page and a 200.
    private static void MapUnknownRoutes(WebApplication app)
    {
        app.Map(RouteConstants.Api, ReturnNotFound);
        app.Map(RouteConstants.Bff, ReturnNotFound);
    }

    private static void SetCacheControl(StaticFileResponseContext file)
    {
        var isAsset = file.Context.Request.Path.StartsWithSegments(RouteConstants.Assets);
        var cacheControl = isAsset ? CacheConstants.Immutable : CacheConstants.Revalidate;
        file.Context.Response.Headers.CacheControl = cacheControl;
    }

    private static IResult ReturnNotFound() => TypedResults.NotFound();
}