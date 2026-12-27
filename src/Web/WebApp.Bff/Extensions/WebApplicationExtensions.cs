using Dilcore.WebApp.Bff.Authentication;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Middleware;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.StaticFiles;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class WebApplicationExtensions
{
    public static WebApplication ConfigureBff(this WebApplication app)
    {
        WarnWhenSignInIsOff(app);

        // Set by the launch profile of `make dev`. Every other run serves the built React files.
        var devServer = app.Configuration.GetSection(nameof(SpaDevServerSettings)).Get<SpaDevServerSettings>();
        if (string.IsNullOrEmpty(devServer?.Url))
        {
            MapBuiltSpa(app);
        }
        else
        {
            MapSpaDevServer(app, devServer.Url);
        }

        app.MapIdentityEndpoints();
        app.MapHealthChecks(RouteConstants.Health);

        return app;
    }

    private static void WarnWhenSignInIsOff(WebApplication app)
    {
        if (!app.Services.GetRequiredService<ClerkClientSettings>().HasClient)
        {
            app.Logger.LogSignInDisabled();
        }
    }

    // Vite needs inline scripts for hot reload, so it gets no security headers.
    private static void MapSpaDevServer(WebApplication app, string url)
    {
        app.UseAuthentication();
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

    private static IResult ReturnNotFound() => Results.NotFound();
}