using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApp.Bff.Tests;

internal sealed class BffFactory : WebApplicationFactory<Program>
{
    private const string DevServerUrlKey = "SpaDevServerSettings:Url";
    private const string AppConfigEndpointKey = "AppConfigEndpoint";

    private readonly string _environment;
    private readonly string? _devServerUrl;
    private readonly string? _webRoot;

    public BffFactory(string environment, string? devServerUrl = null, string? webRoot = null)
    {
        _environment = environment;
        _devServerUrl = devServerUrl;
        _webRoot = webRoot;
    }

    public Dictionary<string, string?> Settings { get; } = [];

    public Action<IServiceCollection>? ConfigureServices { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        AddSettings(builder);
        builder.ConfigureTestServices(AddTestServices);
        UseWebRoot(builder);
    }

    private void AddSettings(IWebHostBuilder builder)
    {
        // UseSetting is visible while services are registered, unlike ConfigureAppConfiguration.
        if (_devServerUrl is { } devServerUrl)
        {
            builder.UseSetting(DevServerUrlKey, devServerUrl);
        }

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        KeepAppConfigurationOff(builder);
    }

    // The app adds process variables after these settings, so an endpoint there would win.
    private static void KeepAppConfigurationOff(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable(AppConfigEndpointKey, null);
        builder.UseSetting(AppConfigEndpointKey, string.Empty);
    }

    private void AddTestServices(IServiceCollection services) => ConfigureServices?.Invoke(services);

    private void UseWebRoot(IWebHostBuilder builder)
    {
        if (_webRoot is null)
        {
            return;
        }

        builder.UseWebRoot(_webRoot);
    }
}