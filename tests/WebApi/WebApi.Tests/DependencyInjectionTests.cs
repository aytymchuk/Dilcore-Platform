using System.Diagnostics;
using Dilcore.Extensions.OpenApi;
using Dilcore.Extensions.OpenApi.Abstractions;
using Dilcore.FluentValidation.Extensions.MinimalApi;
using Dilcore.MultiTenant.Http.Extensions;
using Dilcore.Telemetry.Extensions.OpenTelemetry;
using Dilcore.WebApi.Extensions;
using Dilcore.WebApi.Infrastructure.Exceptions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Dilcore.WebApi.Tests;

[TestFixture]
public class DependencyInjectionTests
{
    [Test]
    public void AddTelemetry_ShouldRegisterOpenTelemetryServices()
    {
        // Act
        using var serviceProvider = BuildTelemetryProvider(includeConnectionString: true);

        // Assert
        serviceProvider.GetService<LoggerProvider>().ShouldNotBeNull("LoggerProvider should be registered");
        serviceProvider.GetService<TracerProvider>().ShouldNotBeNull("TracerProvider should be registered");
        serviceProvider.GetService<MeterProvider>().ShouldNotBeNull("MeterProvider should be registered");
    }

    [Test]
    public void AddTelemetry_ShouldRegisterProcessors()
    {
        // Act
        using var serviceProvider = BuildTelemetryProvider(includeConnectionString: false);

        // Assert
        serviceProvider.GetService<UnifiedLogRecordProcessor>()
            .ShouldNotBeNull("UnifiedLogRecordProcessor should be registered");
        serviceProvider.GetService<UnifiedActivityProcessor>()
            .ShouldNotBeNull("UnifiedActivityProcessor should be registered");
    }

    [Test]
    public void Verify_DI_Container_Is_Valid()
    {
        // Act
        var services = new ServiceCollection();
        var configuration = CreateHostConfiguration();
        var envMock = CreateHostEnvironment();
        RegisterHostPipeline(services, configuration, envMock.Object);
        using var serviceProvider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        // Assert
        serviceProvider.ShouldNotBeNull();
    }

    private static ServiceProvider BuildTelemetryProvider(bool includeConnectionString)
    {
        var services = new ServiceCollection();
        var configuration = CreateTelemetryConfiguration(includeConnectionString);
        var envMock = CreateApplicationEnvironment();

        services.AddMultiTenancy();
        services.AddTelemetry(configuration, envMock.Object);
        return services.BuildServiceProvider();
    }

    private static IConfiguration CreateTelemetryConfiguration(bool includeConnectionString)
    {
        var values = new Dictionary<string, string?>
        {
            { "Telemetry:ServiceName", "TestService" }
        };

        if (includeConnectionString)
        {
            values["Telemetry:ConnectionString"] = "InstrumentationKey=00000000-0000-0000-0000-000000000000;";
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static Mock<IWebHostEnvironment> CreateApplicationEnvironment()
    {
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.ApplicationName).Returns("TestService");
        return envMock;
    }

    private static IConfiguration CreateHostConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Telemetry:ServiceName", "TestService" },
                { "Telemetry:ConnectionString", "InstrumentationKey=00000000-0000-0000-0000-000000000000;" },
                { "ApplicationSettings:Name", "TestService" }
            })
            .Build();
    }

    private static Mock<IWebHostEnvironment> CreateHostEnvironment()
    {
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.EnvironmentName).Returns("Development");
        envMock.Setup(e => e.ApplicationName).Returns(typeof(Program).Assembly.GetName().Name!);
        return envMock;
    }

    private static void RegisterHostPipeline(
        IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        RegisterAspNetCoreServices(services, environment);
        RegisterPlatformServices(services, configuration, environment);
    }

    private static void RegisterAspNetCoreServices(IServiceCollection services, IWebHostEnvironment environment)
    {
        services.AddSingleton(environment);
        services.AddSingleton<IHostEnvironment>(environment);
        services.AddControllers();
        services.AddRouting();
        services.AddLogging();
        var diagnosticListener = new DiagnosticListener("Test");
        services.AddSingleton<DiagnosticSource>(diagnosticListener);
        services.AddSingleton(diagnosticListener);
    }

    private static void RegisterPlatformServices(
        IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        services.AddAppSettings(configuration);
        services.AddOpenApiDocumentation(ConfigureTestOpenApi);
        services.AddTelemetry(configuration, environment);
        services.AddProblemDetailsServices();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddCorsPolicy();
        services.AddFluentValidation(typeof(Program).Assembly);
        services.AddMultiTenancy();
    }

    private static void ConfigureTestOpenApi(OpenApiSettings options)
    {
        options.Name = "Test API";
    }
}