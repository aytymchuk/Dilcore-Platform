using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>An entity in between: creating it with its relationships, and how it and its ends are shown.</summary>
[TestFixture]
public class BffEntityInBetweenTests : BffApiTestBase
{
    private const string Path = "/bff/workspaces/acme/entities";
    private const string OrderId = "44444444-4444-4444-4444-444444444444";
    private const string ProductId = "66666666-6666-6666-6666-666666666666";
    private const string LineId = "77777777-7777-7777-7777-777777777777";
    private const string ManyToOne = "ManyToOne";

    [Test]
    public async Task Post_EntityWithRelationships_SendsThemAsReferences()
    {
        // Arrange
        var typed = new { name = "Order product", relationships = new[] { Typed(OrderId), Typed(ProductId) } };

        // Act
        using var response = await Spa.PostAsJsonAsync(Path, typed);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Api.Requests.ShouldHaveSingleItem().Body.ShouldContain(
            $"\"references\":[{Sent(OrderId)},{Sent(ProductId)}],\"tags\":[]");
    }

    [TestCase("{\"name\":\"Line\"}")]
    [TestCase("{\"name\":\"Line\",\"relationships\":null}")]
    public async Task Post_EntityWithoutRelationships_SendsNoReferences(string typed)
    {
        // Arrange
        using var content = Json(typed);

        // Act
        using var response = await Spa.PostAsync(Path, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Api.Requests.ShouldHaveSingleItem().Body.ShouldContain("\"references\":[]");
    }

    [Test]
    public async Task Post_EntityWithANullRelationship_IsRefused()
    {
        // Arrange
        using var content = Json("{\"name\":\"Line\",\"relationships\":[null]}");

        // Act
        using var response = await Spa.PostAsync(Path, content);

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Api.Requests.ShouldBeEmpty();
    }

    [TestCase(400, "VALIDATION_ERROR")]
    [TestCase(409, "RELATED_RELATIONSHIP_NAME_TAKEN")]
    public async Task Post_RefusedRelationshipOfNewEntity_KeepsWhichOne(int status, string code)
    {
        // Arrange
        Api.Respond = RefusingReference(status, code);

        // Act
        using var response = await Spa.PostAsJsonAsync(Path, new { name = "Line" });

        // Assert
        var problem = await response.ShouldBeProblemAsync((HttpStatusCode)status, code);
        problem.GetProperty("errors").GetRawText().ShouldBe("{\"references[1]\":[\"Refused.\"]}");
    }

    [Test]
    public async Task Get_EntityInBetween_NamesWhatItConnects()
    {
        // Arrange
        Api.Respond = Answering(Line(ManyToOne, ManyToOne));

        // Act
        var entity = await ReadAsync($"{Path}/{LineId}");

        // Assert
        entity.GetProperty("connects").GetRawText().ShouldBe("[\"Order\",\"product\"]");
    }

    [TestCase(ManyToOne)]
    [TestCase(ManyToOne, "OneToMany")]
    [TestCase(ManyToOne, "OneToOne")]
    [TestCase(ManyToOne, ManyToOne, ManyToOne)]
    public async Task Get_EntityThatIsNotInBetween_ConnectsNothing(params string[] types)
    {
        // Arrange
        Api.Respond = Answering(Line(types));

        // Act
        var entity = await ReadAsync($"{Path}/{LineId}");

        // Assert
        entity.GetProperty("connects").GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task Get_RelationshipToEntityInBetween_SaysWhereItLeads()
    {
        // Arrange
        var order = Line("OneToMany");
        order.References[0].LeadsTo = new() { EntityId = new Guid(ProductId), EntityDisplayName = "Product" };
        Api.Respond = Answering(order);

        // Act
        var entity = await ReadAsync($"{Path}/{LineId}");

        // Assert
        entity.GetProperty("relationships")[0].GetProperty("leadsTo").GetRawText()
            .ShouldBe($"{{\"entityId\":\"{ProductId}\",\"entityName\":\"Product\"}}");
    }

    [Test]
    public async Task Get_Entities_NamesWhatAnEntityInBetweenConnects()
    {
        // Arrange
        var page = new PagedResult<EntityDefinitionDto> { Items = [Line(ManyToOne, ManyToOne)], TotalCount = 1 };
        Api.Respond = Answering(page);

        // Act
        var list = await ReadAsync(Path);

        // Assert
        list.GetProperty("items")[0].GetProperty("connects").GetRawText().ShouldBe("[\"Order\",\"product\"]");
    }

    private async Task<JsonElement> ReadAsync(string path)
    {
        using var response = await Spa.GetAsync(path);

        return await response.ReadJsonAsync();
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static object Typed(string entityId) => new { type = ManyToOne, entityId, name = "Order" };

    private static string Sent(string entityId) =>
        "{\"schemaName\":null,\"referenceType\":\"ManyToOne\",\"relatedEntityDefinitionId\":\"" + entityId +
        "\",\"name\":\"Order\",\"description\":null,\"reverseSchemaName\":null,\"reverseName\":null," +
        "\"reverseDescription\":null}";

    // The sides lead to Order and then product, which has no display name.
    private static EntityDefinitionDto Line(params string[] types) => new()
    {
        Id = new Guid(LineId),
        DisplayName = "Order product",
        References = types.Select(Reference).ToList()
    };

    private static EntityReferenceDto Reference(string type, int position) => new()
    {
        ReferenceType = type,
        RelatedEntityDefinitionId = new Guid(position == 0 ? OrderId : ProductId),
        RelatedEntitySchemaName = position == 0 ? "order" : "product",
        RelatedEntityDisplayName = position == 0 ? "Order" : null
    };

    private static RequestDelegate Answering<T>(T answer)
    {
        return WriteAsync;

        Task WriteAsync(HttpContext context) => context.Response.WriteAsJsonAsync(answer, JsonSerializerOptions.Web);
    }

    private static RequestDelegate RefusingReference(int status, string code)
    {
        return WriteAsync;

        Task WriteAsync(HttpContext context) => AnswerRefusedReferenceAsync(context, status, code);
    }

    private static Task AnswerRefusedReferenceAsync(HttpContext context, int status, string code)
    {
        var errors = new Dictionary<string, string[]> { ["references[1]"] = ["Refused."] };
        var problem = new { errorCode = code, detail = "Refused.", errors };
        context.Response.StatusCode = status;

        return context.Response.WriteAsJsonAsync(problem, JsonSerializerOptions.Web, "application/problem+json");
    }
}