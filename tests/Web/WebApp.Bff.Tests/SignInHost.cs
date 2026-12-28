using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The BFF with Clerk configured, faked on the back channel, and a browser-like client.</summary>
internal sealed class SignInHost : IDisposable
{
    public const string SessionCookie = "__Host-dilcore-session";

    private static readonly Uri Address = new("https://localhost");

    private readonly TestWebRoot _webRoot = new();
    private readonly BffFactory _factory;
    private readonly CookieContainer _cookies = new();
    private readonly Action<IServiceCollection>? _configureServices;

    public SignInHost(Action<BffFactory>? configure = null)
    {
        _factory = new BffFactory(TestEnvironments.Testing, webRoot: _webRoot.Path);
        ClerkTestSettings.Apply(_factory.Settings);
        configure?.Invoke(_factory);
        _configureServices = _factory.ConfigureServices;
        _factory.ConfigureServices = ReplaceServices;
        Client = _factory.CreateDefaultClient(Address, new CookieContainerHandler(_cookies));
    }

    public FakeClerk Clerk { get; } = new();

    public RecordingCache Cache { get; } = new();

    public AdjustableTimeProvider Time { get; } = new();

    public HttpClient Client { get; }

    /// <summary>A client that calls /api as the React app does, with the cookies of <see cref="Client"/>.</summary>
    public HttpClient CreateApiClient()
    {
        var address = new Uri(Address, "api");

        return _factory.CreateDefaultClient(address, new SpaHeadersHandler(), new CookieContainerHandler(_cookies));
    }

    /// <summary>Sends a request the way the browser would, with its Fetch Metadata.</summary>
    public Task<HttpResponseMessage> SendAsync(string path, string? site = "same-origin", bool csrf = false)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (site is { } fetchSite)
        {
            request.Headers.Add("Sec-Fetch-Site", fetchSite);
        }

        if (csrf)
        {
            request.Headers.Add("X-CSRF", "1");
        }

        return Client.SendAsync(request);
    }

    public Task<HttpResponseMessage> GetSessionAsync() => SendAsync("/bff/session", csrf: true);

    public async Task<Dictionary<string, string>> StartLoginAsync(string path = "/bff/login")
    {
        using var response = await SendAsync(path);
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        var parameters = query.ToDictionary(Name, Value);
        Clerk.Nonce = parameters.GetValueOrDefault("nonce", string.Empty);

        return parameters;
    }

    public async Task<HttpResponseMessage> SignInAsync(string path = "/bff/login")
    {
        var parameters = await StartLoginAsync(path);

        return await ReturnFromClerkAsync(parameters);
    }

    /// <summary>The redirect back from Clerk for a login that <see cref="StartLoginAsync"/> began.</summary>
    public Task<HttpResponseMessage> ReturnFromClerkAsync(Dictionary<string, string> login)
    {
        var state = Uri.EscapeDataString(login["state"]);

        return SendAsync($"/signin-oidc?code=the-code&state={state}", "cross-site");
    }

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
        _webRoot.Dispose();
    }

    private static string Name(KeyValuePair<string, StringValues> pair) => pair.Key;

    private static string Value(KeyValuePair<string, StringValues> pair) => pair.Value.ToString();

    private void ReplaceServices(IServiceCollection services)
    {
        _configureServices?.Invoke(services);
        services.AddSingleton<IDistributedCache>(Cache);
        services.AddSingleton<TimeProvider>(Time);
        services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, UseFakeClerk);
        services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, UseTime);
        services.PostConfigure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, UseTime);
    }

    private void UseFakeClerk(OpenIdConnectOptions options)
    {
        options.ConfigurationManager = new FakeClerkConfigurationManager(Clerk);
        options.Backchannel = new HttpClient(Clerk);
    }

    private void UseTime(Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions options) =>
        options.TimeProvider = Time;
}