using Dilcore.Configuration.Extensions;
using Dilcore.WebApp.Bff.Constants;
using Dilcore.WebApp.Bff.Settings;

namespace Dilcore.WebApp.Bff.Extensions;

internal static class WebApplicationExtensions
{
    public static WebApplication ConfigureBff(this WebApplication app)
    {
        app.MapHealthChecks(RouteConstants.Health);
        MapSpaDevServer(app);

        return app;
    }

    private static void MapSpaDevServer(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var settings = app.Configuration.GetRequiredSettings<SpaDevServerSettings>();
        app.MapForwarder(RouteConstants.CatchAll, settings.Url);
    }
}