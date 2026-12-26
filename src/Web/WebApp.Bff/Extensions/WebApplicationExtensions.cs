using Dilcore.Configuration.Extensions;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Middleware;
using Dilcore.WebApp.Bff.Settings;
using Microsoft.AspNetCore.StaticFiles;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class WebApplicationExtensions
{
    public static WebApplication ConfigureBff(this WebApplication app)
    {
        // Vite needs inline scripts for hot reload, so Development gets no security headers.
        if (app.Environment.IsDevelopment())
        {
            MapSpaDevServer(app);
        }
        else
        {
            MapBuiltSpa(app);
        }

        app.MapHealthChecks(RouteConstants.Health);

        return app;
    }

    private static void MapSpaDevServer(WebApplication app)
    {
        var settings = app.Configuration.GetRequiredSettings<SpaDevServerSettings>();
        app.MapForwarder(RouteConstants.CatchAll, settings.Url);
    }

    private static void MapBuiltSpa(WebApplication app)
    {
        var files = new StaticFileOptions { OnPrepareResponse = SetCacheControl };

        app.UseHsts();
        app.Use(SecurityHeadersMiddleware.ApplyAsync);
        app.UseStaticFiles(files);

        // Without these, an unknown API path would get the React page and a 200.
        app.Map(RouteConstants.Api, ReturnNotFound);
        app.Map(RouteConstants.Bff, ReturnNotFound);
        app.MapFallbackToFile(RouteConstants.IndexFile, files);
    }

    private static void SetCacheControl(StaticFileResponseContext file)
    {
        var isAsset = file.Context.Request.Path.StartsWithSegments(RouteConstants.Assets);
        var cacheControl = isAsset ? CacheConstants.Immutable : CacheConstants.Revalidate;
        file.Context.Response.Headers.CacheControl = cacheControl;
    }

    private static IResult ReturnNotFound() => Results.NotFound();
}