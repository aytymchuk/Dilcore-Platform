using System.Collections.Concurrent;
using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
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

    public static PagedResult<EntityDefinitionDto> Entities { get; } = new() { Items = [Listed()], TotalCount = 21 };

    public static EntityTagsDto Tags { get; } = new() { Tags = ["sales", "stock"] };

    /// <summary>One entity on its own, based on another one.</summary>
    public static EntityDefinitionDto Vip { get; } = new()
    {
        Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
        ETag = 638000000000000002,
        SchemaName = "vip",
        DisplayName = "Vip",
        ExtendsEntityId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        Fields = [Text("name", "Name"), Text("level", "Level")],
        Bases = [CustomerAsBase()],
        Derived = [new() { EntityId = Guid.Parse("66666666-6666-6666-6666-666666666666"), EntityDisplayName = "Gold", BasedOnEntityId = Guid.Parse("11111111-1111-1111-1111-111111111111"), References = [new() { SchemaName = "payer", Name = "Payer" }] }]
    };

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
            ("GET", "/blueprints/entity-definitions") => TypedResults.Ok(Entities),
            ("GET", "/blueprints/entity-definitions/tags") => TypedResults.Ok(Tags),
            _ => Definition(request)
        };

        return result.ExecuteAsync(context);
    }

    private static IResult Definition(HttpRequest request) => (request.Method, request.Path.Value) switch
    {
        ("POST", "/blueprints/entity-definitions") => TypedResults.Created("/blueprints/entity-definitions/1", Vip),
        ("GET" or "PUT", "/blueprints/entity-definitions/33333333-3333-3333-3333-333333333333") =>
            TypedResults.Ok(Customer()),
        ("GET" or "PUT", "/blueprints/entity-definitions/55555555-5555-5555-5555-555555555555") => TypedResults.Ok(Vip),
        ("DELETE", "/blueprints/entity-definitions/33333333-3333-3333-3333-333333333333") => TypedResults.NoContent(),
        _ => Relationship(request)
    };

    private static IResult Relationship(HttpRequest request) => (request.Method, request.Path.Value) switch
    {
        ("POST", "/blueprints/entity-definitions/33333333-3333-3333-3333-333333333333/references") =>
            TypedResults.Ok(Customer()),
        ("PUT", "/blueprints/entity-definitions/33333333-3333-3333-3333-333333333333/references/orders") =>
            TypedResults.Ok(Customer()),
        ("DELETE", "/blueprints/entity-definitions/33333333-3333-3333-3333-333333333333/references/orders") =>
            TypedResults.NoContent(),
        _ => TypedResults.NotFound()
    };

    private static EntityDefinitionDto Customer() => new()
    {
        Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        ETag = 5,
        SchemaName = "customer",
        DisplayName = "Customer",
        Description = "People we sell to",
        IsAbstract = true,
        Fields = [Text("name", "Name"), Contact()],
        RetiredFieldPaths = ["phone"],
        References = [Orders(), Side("Order"), new() { RelatedEntitySchemaName = "address" }],
        Tags = ["sales"]
    };

    // A row of the list also names the entities based on it.
    private static EntityDefinitionDto Listed()
    {
        var customer = Customer();
        customer.Derived = [new() { EntityDisplayName = "Person" }, new() { EntityDisplayName = "Company" }];

        return customer;
    }

    private static BaseEntityDto CustomerAsBase() => new()
    {
        EntityId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
        EntityDisplayName = "Customer",
        Fields = [Text("email", "Email")],
        References = [Orders()]
    };

    private static FieldDefinitionDto Contact() => new()
    {
        SchemaName = "contact",
        DisplayName = "Contact",
        Type = FieldDefinitionDto.TypeObject,
        Description = "How to reach them",
        Fields = [Text("email", "Email")]
    };

    private static FieldDefinitionDto Text(string schemaName, string displayName) =>
        new() { SchemaName = schemaName, DisplayName = displayName, Type = FieldDefinitionDto.TypeString };

    private static EntityReferenceDto Orders()
    {
        var side = Side("Order");
        side.SchemaName = "orders";
        side.ReferenceType = "OneToMany";
        side.Name = "Orders";
        side.Description = "What they bought";
        side.ReverseSchemaName = "buyer";
        side.ReverseName = "Buyer";
        side.ReverseDescription = "Who bought it";

        return side;
    }

    private static EntityReferenceDto Side(string related) => new()
    {
        RelatedEntityDefinitionId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        RelatedEntitySchemaName = "order",
        RelatedEntityDisplayName = related
    };
}