using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Dilcore.WebApp.Bff.Tests;

internal sealed class BffFactory : WebApplicationFactory<Program>
{
    private const string DevServerUrlKey = "SpaDevServerSettings:Url";

    private readonly string _environment;
    private readonly string _devServerUrl;

    public BffFactory(string environment, string devServerUrl)
    {
        _environment = environment;
        _devServerUrl = devServerUrl;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration(AddDevServerUrl);
    }

    private void AddDevServerUrl(IConfigurationBuilder configuration)
    {
        var settings = new Dictionary<string, string?> { [DevServerUrlKey] = _devServerUrl };
        configuration.AddInMemoryCollection(settings);
    }
}