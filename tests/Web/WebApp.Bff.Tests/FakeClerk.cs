using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Answers the BFF's back channel as Clerk would, with locally signed ID tokens.</summary>
internal sealed class FakeClerk : HttpMessageHandler
{
    public const string AuthorizeEndpoint = ClerkTestSettings.Authority + "/oauth/authorize";
    public const string EndSessionEndpoint = ClerkTestSettings.Authority + "/oauth/end_session";
    public const string TokenEndpoint = ClerkTestSettings.Authority + "/oauth/token";

    private readonly RsaSecurityKey _key = new(RSA.Create(2048));
    private int _issued;

    public ConcurrentQueue<Dictionary<string, string>> TokenRequests { get; } = new();

    public string Nonce { get; set; } = string.Empty;

    /// <summary>The email claim of the ID token. Null leaves it out.</summary>
    public string? Email { get; set; } = "ada@example.com";

    public bool FailRefresh { get; set; }

    public bool Unreachable { get; set; }

    public TimeSpan RefreshDelay { get; set; }

    /// <summary>When set, a refresh waits here, so that a test can act while it is pending.</summary>
    public TestGate? RefreshGate { get; set; }

    /// <summary>When set, completes once an authorization code has been exchanged for tokens.</summary>
    public TaskCompletionSource? CodeExchange { get; set; }

    public OpenIdConnectConfiguration Configuration()
    {
        var configuration = new OpenIdConnectConfiguration
        {
            Issuer = ClerkTestSettings.Authority,
            AuthorizationEndpoint = AuthorizeEndpoint,
            EndSessionEndpoint = EndSessionEndpoint,
            TokenEndpoint = TokenEndpoint
        };
        configuration.SigningKeys.Add(_key);

        return configuration;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var form = await ReadFormAsync(request, cancellationToken);
        TokenRequests.Enqueue(form);

        if (form["grant_type"] == "refresh_token")
        {
            return await RefreshAsync(cancellationToken);
        }

        return ExchangeCode();
    }

    private HttpResponseMessage ExchangeCode()
    {
        var response = Tokens();
        CodeExchange?.TrySetResult();

        return response;
    }

    private async Task<HttpResponseMessage> RefreshAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(RefreshDelay, cancellationToken);
        await (RefreshGate?.PassAsync() ?? Task.CompletedTask);

        return FailRefresh ? Json(HttpStatusCode.BadRequest, new { error = "invalid_grant" }) : Tokens();
    }

    private static async Task<Dictionary<string, string>> ReadFormAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        var pairs = body.Split('&').Select(SplitPair);

        return pairs.ToDictionary(Name, Value);
    }

    private static string Name(string[] pair) => pair[0];

    private static string Value(string[] pair) => pair[1];

    private static string[] SplitPair(string pair)
    {
        var parts = pair.Split('=', 2);

        return [Decode(parts[0]), Decode(parts[1])];
    }

    private static string Decode(string value) => Uri.UnescapeDataString(value.Replace('+', ' '));

    private static HttpResponseMessage Json(HttpStatusCode status, object body)
    {
        var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        return new HttpResponseMessage(status) { Content = content };
    }

    private HttpResponseMessage Tokens()
    {
        var number = Interlocked.Increment(ref _issued);
        var body = new Dictionary<string, object>
        {
            ["access_token"] = $"access-token-{number}",
            ["refresh_token"] = $"refresh-token-{number}",
            ["id_token"] = IdToken(),
            ["token_type"] = "Bearer",
            ["expires_in"] = 3600
        };

        return Json(HttpStatusCode.OK, body);
    }

    private string IdToken()
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = ClerkTestSettings.Authority,
            Audience = ClerkTestSettings.ClientId,
            Claims = Claims(),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.RsaSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    private Dictionary<string, object> Claims()
    {
        var claims = new Dictionary<string, object>
        {
            ["sub"] = "user_123",
            ["given_name"] = "Ada",
            ["family_name"] = "Lovelace",
            ["nonce"] = Nonce
        };
        AddEmail(claims);

        return claims;
    }

    private void AddEmail(Dictionary<string, object> claims)
    {
        if (Email is { } email)
        {
            claims["email"] = email;
        }
    }
}