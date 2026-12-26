using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Dilcore.Telemetry.Extensions.OpenTelemetry;

public static class TelemetryExtensions
{
    public static IServiceCollection AddTelemetry(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment env)
    {
        var settings = configuration.GetSection(nameof(TelemetrySettings)).Get<TelemetrySettings>() ?? new TelemetrySettings();
        services.AddSingleton(settings);

        var serviceVersion = configuration[Configuration.AspNetCore.Constants.BuildVersionKey] ?? Configuration.AspNetCore.Constants.DefaultBuildVersion;

        services.AddHttpContextAccessor();
        RegisterUnifiedProcessors(services);
        var otel = services.AddOpenTelemetry()
            .ConfigureResource(ConfigureResource);

        void ConfigureResource(ResourceBuilder resource) =>
            resource.AddService(env.ApplicationName, serviceVersion: serviceVersion);
        ConfigureExporters(otel, settings);
        return services;
    }

    private static void RegisterUnifiedProcessors(IServiceCollection services)
    {
        services.AddSingleton<UnifiedLogRecordProcessor>();
        services.AddSingleton<UnifiedActivityProcessor>();
        services.ConfigureOpenTelemetryTracerProvider(AddActivityProcessor);
        services.ConfigureOpenTelemetryLoggerProvider(AddLogRecordProcessor);
    }

    private static void ConfigureExporters(global::OpenTelemetry.OpenTelemetryBuilder otel, TelemetrySettings settings)
    {
        if (!string.IsNullOrEmpty(settings.ApplicationInsightsConnectionString))
        {
            ConfigureAzureMonitor(otel, settings);
            return;
        }

        ConfigureLocalExporters(otel);
    }

    private static void ConfigureAzureMonitor(global::OpenTelemetry.OpenTelemetryBuilder otel, TelemetrySettings settings)
    {
        otel.UseAzureMonitor(ConfigureAzureMonitorOptions);
        otel.WithTracing(AddApplicationSource);

        void ConfigureAzureMonitorOptions(Azure.Monitor.OpenTelemetry.AspNetCore.AzureMonitorOptions options) =>
            options.ConnectionString = settings.ApplicationInsightsConnectionString;
    }

    private static void ConfigureLocalExporters(global::OpenTelemetry.OpenTelemetryBuilder otel)
    {
        otel.WithTracing(ConfigureLocalTracing)
            .WithMetrics(ConfigureLocalMetrics)
            .WithLogging(ConfigureLocalLogging);
    }

    private static void AddActivityProcessor(IServiceProvider serviceProvider, TracerProviderBuilder builder) =>
        builder.AddProcessor(serviceProvider.GetRequiredService<UnifiedActivityProcessor>());

    private static void AddLogRecordProcessor(IServiceProvider serviceProvider, LoggerProviderBuilder builder) =>
        builder.AddProcessor(serviceProvider.GetRequiredService<UnifiedLogRecordProcessor>());

    private static void AddApplicationSource(TracerProviderBuilder tracing) =>
        tracing.AddSource("Application.Operations");

    private static void ConfigureLocalTracing(TracerProviderBuilder tracing)
    {
        tracing.AddSource("Application.Operations");
        tracing.AddAspNetCoreInstrumentation();
        tracing.AddHttpClientInstrumentation();
        tracing.AddConsoleExporter();
    }

    private static void ConfigureLocalMetrics(MeterProviderBuilder metrics)
    {
        metrics.AddAspNetCoreInstrumentation();
        metrics.AddHttpClientInstrumentation();
        metrics.AddConsoleExporter();
    }

    private static void ConfigureLocalLogging(LoggerProviderBuilder logging) =>
        logging.AddConsoleExporter();
}
