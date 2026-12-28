using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Forwarder;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The BFF in front of the stub API, with a signed-in user.</summary>
public abstract class ApiProxyTestBase
{
    private protected const string BaseUrlKey = "ApiSettings:BaseUrl";

    private protected StubPlatformApi Api { get; private set; } = null!;

    private protected SignInHost Host { get; private set; } = null!;

    private protected HttpClient Spa { get; private set; } = null!;

    private protected virtual TimeSpan? ActivityTimeout => null;

    private protected virtual string? BaseUrl => Api.Url;

    [SetUp]
    public async Task StartAsync()
    {
        Api = await StubPlatformApi.StartAsync();
        Host = new SignInHost(Configure);
        using var response = await Host.SignInAsync();
        Spa = Host.CreateApiClient();
    }

    [TearDown]
    public async Task StopAsync()
    {
        Spa.Dispose();
        Host.Dispose();
        await Api.DisposeAsync();
    }

    private void Configure(BffFactory factory)
    {
        factory.Settings[BaseUrlKey] = BaseUrl;
        factory.ConfigureServices = AddServices;
    }

    private protected virtual void AddServices(IServiceCollection services) => ShortenTimeout(services);

    private void ShortenTimeout(IServiceCollection services)
    {
        if (ActivityTimeout is { } timeout)
        {
            services.AddSingleton(new ForwarderRequestConfig { ActivityTimeout = timeout });
        }
    }
}