using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;

namespace Dilcore.WebApi.Extensions;

public static class CorsExtensions
{
    public static IServiceCollection AddCorsPolicy(this IServiceCollection services)
    {
        services.AddCors();
        services.Configure<ForwardedHeadersOptions>(ConfigureForwardedHeaders);

        return services;
    }

    public static WebApplication UseCorsPolicy(this WebApplication app)
    {
        app.UseForwardedHeaders();
        ApplyCorsPolicy(app);
        return app;
    }

    private static void ApplyCorsPolicy(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseCors(AllowAnyCors);
            return;
        }

        UseConfiguredCors(app);
    }

    private static void UseConfiguredCors(WebApplication app)
    {
        var allowedOrigins = app.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        LogIfAllowedOriginsEmpty(app, allowedOrigins);
        app.UseCors(ConfigureAllowedOrigins);

        void ConfigureAllowedOrigins(CorsPolicyBuilder policy)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    }

    private static void ConfigureForwardedHeaders(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
    }

    private static void AllowAnyCors(CorsPolicyBuilder policy)
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    }

    private static void LogIfAllowedOriginsEmpty(WebApplication app, string[] allowedOrigins)
    {
        if (allowedOrigins.Length != 0)
        {
            return;
        }

        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        logger.LogCorsAllowedOriginsEmpty();
    }
}
