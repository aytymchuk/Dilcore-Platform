using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

internal sealed class StubDevServer : IAsyncDisposable
{
    public const string BodyPrefix = "dev-server:";

    private const string AnyFreePort = "http://127.0.0.1:0";

    private readonly WebApplication _app;

    private StubDevServer(WebApplication app)
    {
        _app = app;
    }

    public string Url => _app.Urls.First();

    public static async Task<StubDevServer> StartAsync()
    {
        var app = WebApplication.CreateBuilder().Build();
        app.Urls.Add(AnyFreePort);
        app.Run(WriteRequestPathAsync);

        await app.StartAsync();

        return new StubDevServer(app);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static Task WriteRequestPathAsync(HttpContext context)
    {
        return context.Response.WriteAsync(BodyPrefix + context.Request.Path);
    }
}