using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The BFF in front of the stub API, with a signed-in user.</summary>
public abstract class BffApiTestBase
{
    private protected const string BaseUrlKey = "ApiSettings:BaseUrl";

    private protected StubPlatformApi Api { get; private set; } = null!;

    private protected SignInHost Host { get; private set; } = null!;

    private protected HttpClient Spa { get; private set; } = null!;

    private protected virtual TimeSpan? ApiTimeout => null;

    private protected virtual string? BaseUrl => Api.Url;

    private protected virtual string? Email => "ada@example.com";

    [SetUp]
    public async Task StartAsync()
    {
        Api = await StubPlatformApi.StartAsync();
        Host = new SignInHost(Configure);
        Host.Clerk.Email = Email;
        using var response = await Host.SignInAsync();
        Spa = Host.CreateSpaClient();
    }

    [TearDown]
    public async Task StopAsync()
    {
        Spa.Dispose();
        Host.Dispose();
        await Api.DisposeAsync();
    }

    private protected virtual void AddServices(IServiceCollection services) => ShortenTimeout(services);

    private void Configure(BffFactory factory)
    {
        factory.Settings[BaseUrlKey] = BaseUrl;
        factory.ConfigureServices = AddServices;
    }

    private void ShortenTimeout(IServiceCollection services)
    {
        if (ApiTimeout is { } timeout)
        {
            services.ConfigureAll<HttpClientFactoryOptions>(new ClientTimeout(timeout).Apply);
        }
    }
}