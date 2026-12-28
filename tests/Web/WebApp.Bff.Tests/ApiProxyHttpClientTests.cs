using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The proxy's connections come from the HTTP client factory, under one client name.</summary>
[TestFixture]
public class ApiProxyHttpClientTests : ApiProxyTestBase
{
    private const string ClientName = "platform-api";

    private readonly ConcurrentQueue<string> _sent = new();

    private protected override void AddServices(IServiceCollection services) =>
        services.AddHttpClient(ClientName).AddHttpMessageHandler(CreateRecorder);

    [Test]
    public async Task Get_ProxiedPath_IsSentThroughTheNamedClient()
    {
        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        _sent.ShouldContain("/users/me");
    }

    [Test]
    public async Task Get_AfterTheApiSetACookie_DoesNotSendItBack()
    {
        // Arrange
        Api.Respond = SetCookieAsync;
        using var first = await Spa.GetAsync("/api/users/me");

        // Act
        using var second = await Spa.GetAsync("/api/users/me");

        // Assert
        Api.Requests.Count.ShouldBe(2);
        Api.Requests.ShouldAllBe(request => !request.Headers.ContainsKey("Cookie"));
    }

    private static Task SetCookieAsync(HttpContext context)
    {
        context.Response.Headers.SetCookie = "api-session=1; Path=/";

        return Task.CompletedTask;
    }

    private RecordingHandler CreateRecorder() => new(_sent);
}