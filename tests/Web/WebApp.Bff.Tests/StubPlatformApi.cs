using System.Collections.Concurrent;
using Dilcore.Identity.Contracts.Permissions;
using Dilcore.Identity.Contracts.Profile;
using Dilcore.Tenancy.Contracts.Tenants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The Platform API on a real port, answering with the DTOs of the module contracts.</summary>
internal sealed class StubPlatformApi : IAsyncDisposable
{
    private const string AnyFreePort = "http://127.0.0.1:0";

    private readonly WebApplication _app;

    private StubPlatformApi(WebApplication app)
    {
        _app = app;
    }

    public static UserDto User { get; } =
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "ada@example.com", "Ada", "Lovelace", DateTime.UnixEpoch);

    public static TenantDto Tenant { get; } = new()
    {
        Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        Name = "Acme",
        SystemName = "acme",
        Description = "Rockets",
        CreatedAt = DateTime.UnixEpoch,
        ETag = 638000000000000001
    };

    public static UserPermissionsDto Permissions { get; } =
        new() { Tenant = "acme", Permissions = ["workspace.settings.update"] };

    public string Url => _app.Urls.First();

    public ConcurrentQueue<StubRequest> Requests { get; } = new();

    /// <summary>Replaces the contract answers, so that a test can fail, delay or add headers.</summary>
    public RequestDelegate? Respond { get; set; }

    public static async Task<StubPlatformApi> StartAsync()
    {
        var app = WebApplication.CreateBuilder().Build();
        app.Urls.Add(AnyFreePort);
        var stub = new StubPlatformApi(app);
        app.Run(stub.HandleAsync);

        await app.StartAsync();

        return stub;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private async Task HandleAsync(HttpContext context)
    {
        Requests.Enqueue(await ReadAsync(context.Request));
        await (Respond ?? AnswerWithContractAsync)(context);
    }

    private static async Task<StubRequest> ReadAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);
        var body = await reader.ReadToEndAsync();
        var headers = request.Headers.ToDictionary(Name, Value, StringComparer.OrdinalIgnoreCase);
        var path = request.Path.Value ?? string.Empty;

        return new StubRequest(request.Method, path, request.QueryString.Value ?? string.Empty, headers, body);
    }

    private static string Name(KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues> header) => header.Key;

    private static string Value(KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues> header) =>
        header.Value.ToString();

    private static Task AnswerWithContractAsync(HttpContext context)
    {
        var request = context.Request;
        IResult result = (request.Method, request.Path.Value) switch
        {
            ("GET", "/users/me") => TypedResults.Ok(User),
            ("POST", "/users/register") => TypedResults.Ok(User),
            ("GET", "/tenants") => TypedResults.Ok(new[] { Tenant }),
            ("GET", "/tenants/current") => TypedResults.Ok(Tenant),
            ("POST", "/tenants") => TypedResults.Created("/tenants/current", Tenant),
            ("PUT", "/tenants/current") => TypedResults.Ok(Tenant),
            ("GET", "/users/me/permissions") => TypedResults.Ok(Permissions),
            _ => TypedResults.NotFound()
        };

        return result.ExecuteAsync(context);
    }
}