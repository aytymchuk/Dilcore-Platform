using System.Net.Http.Json;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A BFF endpoint and the Platform API operation behind it.</summary>
public sealed record BffOperation(string Method, string Path, string ApiMethod, string ApiPath, object? Body = null)
{
    private const string Customer = "33333333-3333-3333-3333-333333333333";
    private const string Order = "44444444-4444-4444-4444-444444444444";
    private const string Definitions = "/blueprints/entity-definitions";
    private const string References = $"{Definitions}/{Customer}/references";

    public static readonly BffOperation[] All =
    [
        new("GET", "/bff/profile", "GET", "/users/me"),
        new("POST", "/bff/profile", "POST", "/users/register", new { firstName = "Ada", lastName = "Lovelace" }),
        new("GET", "/bff/workspaces", "GET", "/tenants"),
        new("POST", "/bff/workspaces", "POST", "/tenants", new { name = "Acme" }),
        new("GET", "/bff/workspaces/acme", "GET", "/tenants/current"),
        new("PUT", "/bff/workspaces/acme", "PUT", "/tenants/current", new { name = "Acme", eTag = "7" }),
        new("GET", "/bff/workspaces/acme/permissions", "GET", "/users/me/permissions"),
        new("GET", "/bff/workspaces/acme/entities", "GET", "/blueprints/entity-definitions"),
        new("GET", "/bff/workspaces/acme/entity-tags", "GET", "/blueprints/entity-definitions/tags"),
        new("GET", "/bff/workspaces/acme/entity-bases", "GET", "/blueprints/entity-definitions"),
        new("GET", $"/bff/workspaces/acme/entities/{Customer}", "GET", $"{Definitions}/{Customer}"),
        new("POST", "/bff/workspaces/acme/entities", "POST", Definitions, new { name = "Customer" }),
        new("PUT", $"/bff/workspaces/acme/entities/{Customer}", "PUT", $"{Definitions}/{Customer}", new { eTag = "5" }),
        new("DELETE", $"/bff/workspaces/acme/entities/{Customer}", "DELETE", $"{Definitions}/{Customer}"),
        new("POST", $"/bff/workspaces/acme/entities/{Customer}/relationships", "POST", References,
            new { type = "ManyToOne", entityId = Order, name = "Orders" }),
        new("PUT", $"/bff/workspaces/acme/entities/{Customer}/relationships/orders", "PUT", $"{References}/orders",
            new { eTag = "5", name = "Orders", reverseName = "Customer" }),
        new("DELETE", $"/bff/workspaces/acme/entities/{Customer}/relationships/orders", "DELETE", $"{References}/orders")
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