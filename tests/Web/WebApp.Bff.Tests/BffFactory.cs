using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Dilcore.WebApp.Bff.Tests;

internal sealed class BffFactory : WebApplicationFactory<Program>
{
    private const string DevServerUrlKey = "SpaDevServerSettings:Url";

    private readonly string _environment;
    private readonly string _devServerUrl;
    private readonly string? _webRoot;

    public BffFactory(string environment, string devServerUrl, string? webRoot = null)
    {
        _environment = environment;
        _devServerUrl = devServerUrl;
        _webRoot = webRoot;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration(AddDevServerUrl);
        UseWebRoot(builder);
    }

    private void UseWebRoot(IWebHostBuilder builder)
    {
        if (_webRoot is null)
        {
            return;
        }

        builder.UseWebRoot(_webRoot);
    }

    private void AddDevServerUrl(IConfigurationBuilder configuration)
    {
        var settings = new Dictionary<string, string?> { [DevServerUrlKey] = _devServerUrl };
        configuration.AddInMemoryCollection(settings);
    }
}