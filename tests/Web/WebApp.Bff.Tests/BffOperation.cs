using System.Net.Http.Json;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A BFF endpoint and the Platform API operation behind it.</summary>
public sealed record BffOperation(string Method, string Path, string ApiMethod, string ApiPath, object? Body = null)
{
    public static readonly BffOperation[] All =
    [
        new("GET", "/bff/profile", "GET", "/users/me"),
        new("POST", "/bff/profile", "POST", "/users/register", new { firstName = "Ada", lastName = "Lovelace" }),
        new("GET", "/bff/workspaces", "GET", "/tenants"),
        new("POST", "/bff/workspaces", "POST", "/tenants", new { name = "Acme" }),
        new("GET", "/bff/workspaces/acme", "GET", "/tenants/current"),
        new("PUT", "/bff/workspaces/acme", "PUT", "/tenants/current", new { name = "Acme", eTag = "7" }),
        new("GET", "/bff/workspaces/acme/permissions", "GET", "/users/me/permissions"),
        new("GET", "/bff/workspaces/acme/entities", "GET", "/blueprints/entity-definitions")
    ];

    public HttpRequestMessage ToRequest()
    {
        var request = new HttpRequestMessage(new HttpMethod(Method), Path);
        if (Body is { } body)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    public override string ToString() => $"{Method} {Path}";
}