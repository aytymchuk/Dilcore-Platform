using System.Net.Http.Json;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Connecting an entity to another one, changing the texts and removing the connection.</summary>
[TestFixture]
public class BffRelationshipTests : BffApiTestBase
{
    private const string CustomerId = "33333333-3333-3333-3333-333333333333";
    private const string OrderId = "44444444-4444-4444-4444-444444444444";
    private const string Path = $"/bff/workspaces/acme/entities/{CustomerId}/relationships";

    private const string SentRelationship =
        "{\"schemaName\":\"orders\",\"referenceType\":\"OneToMany\"," +
        "\"relatedEntityDefinitionId\":\"" + OrderId + "\",\"name\":\"Orders\"," +
        "\"description\":\"What they bought\",\"reverseSchemaName\":\"buyer\"," +
        "\"reverseName\":\"Buyer\",\"reverseDescription\":\"\"}";

    [Test]
    public async Task Post_Relationship_SendsWhatWasTypedAndAnswersTheEntity()
    {
        // Arrange
        var typed = TypedRelationship();

        // Act
        using var response = await Spa.PostAsJsonAsync(Path, typed);

        // Assert
        (await response.ReadJsonAsync()).GetProperty("relationships").GetArrayLength().ShouldBe(3);
        Api.Requests.ShouldHaveSingleItem().Body.ShouldBe(SentRelationship);
    }

    [Test]
    public async Task Put_Relationship_SendsTheTextsAndAnswersTheEntity()
    {
        // Arrange
        var typed = new { eTag = "5", name = "Orders", reverseName = "Buyer", reverseDescription = "Who bought it" };

        // Act
        using var response = await Spa.PutAsJsonAsync($"{Path}/orders", typed);

        // Assert
        (await response.ReadJsonAsync()).GetProperty("eTag").GetString().ShouldBe("5");
        Api.Requests.ShouldHaveSingleItem().Body.ShouldBe(
            "{\"eTag\":\"5\",\"name\":\"Orders\",\"description\":null,\"reverseName\":\"Buyer\"," +
            "\"reverseDescription\":\"Who bought it\"}");
    }

    [Test]
    public async Task Delete_Relationship_AnswersItsSchemaName()
    {
        // Act
        using var response = await Spa.DeleteAsync($"{Path}/orders");

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldBe("{\"schemaName\":\"orders\"}");
    }

    [TestCase("POST", Path)]
    [TestCase("PUT", $"{Path}/orders")]
    [TestCase("PUT", $"/bff/workspaces/acme/entities/{CustomerId}")]
    public async Task Save_BasisNotRead_AnswersTheSavedEntity(string method, string path)
    {
        // Arrange
        Api.Respond = AnswerSavedWithoutBasisAsync;
        var content = JsonContent.Create(TypedRelationship());
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = content };

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        await AssertSavedWithoutBasisAsync(response);
        Api.Requests.ShouldHaveSingleItem();
    }

    [TestCase("POST", Path)]
    [TestCase("PUT", $"{Path}/orders")]
    [TestCase("PUT", $"/bff/workspaces/acme/entities/{CustomerId}")]
    public async Task Save_Inheritance_IsAnsweredWithTheSavedEntity(string method, string path)
    {
        // Arrange
        Api.Respond = AnswerVipAsync;
        var content = JsonContent.Create(TypedRelationship());
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = content };

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        var saved = await response.ReadJsonAsync();
        saved.GetProperty("bases").GetArrayLength().ShouldBe(1);
        saved.GetProperty("derived")[0].GetProperty("name").GetString().ShouldBe("Gold");
        saved.GetProperty("basesIncomplete").GetBoolean().ShouldBeFalse();
        saved.GetProperty("derivedIncomplete").GetBoolean().ShouldBeFalse();
        Api.Requests.ShouldHaveSingleItem();
    }

    [TestCase(409, "RELATIONSHIP_NAME_TAKEN")]
    [TestCase(409, "RELATED_RELATIONSHIP_NAME_TAKEN")]
    [TestCase(409, "MODEL_BUSY")]
    [TestCase(400, "RELATIONSHIP_SCHEMA_NAME_RETIRED")]
    [TestCase(400, "RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED")]
    public async Task Post_RefusedRelationship_KeepsItsCodeAndText(int status, string code)
    {
        // Arrange
        Api.Respond = new ProblemAnswer(status, code, "Refused.").WriteAsync;

        // Act
        using var response = await Spa.PostAsJsonAsync(Path, new { type = "OneToOne", entityId = OrderId });

        // Assert
        var problem = await response.ShouldBeProblemAsync((HttpStatusCode)status, code);
        problem.GetProperty("detail").GetString().ShouldBe("Refused.");
    }

    private static async Task AssertSavedWithoutBasisAsync(HttpResponseMessage response)
    {
        var saved = await response.ReadJsonAsync();
        saved.GetProperty("basedOn").GetProperty("id").GetString().ShouldBe(CustomerId);
        saved.GetProperty("basedOn").GetProperty("name").GetString().ShouldBeEmpty();
        saved.GetProperty("basesIncomplete").GetBoolean().ShouldBeTrue();
        saved.GetProperty("derivedIncomplete").GetBoolean().ShouldBeTrue();
        saved.GetProperty("bases").GetArrayLength().ShouldBe(0);
        saved.GetProperty("derived").GetArrayLength().ShouldBe(0);
    }

    private static Task AnswerVipAsync(HttpContext context) =>
        TypedResults.Ok(StubPlatformApi.Vip).ExecuteAsync(context);

    private static Task AnswerSavedWithoutBasisAsync(HttpContext context)
    {
        var saved = new EntityDefinitionDto
        {
            Id = StubPlatformApi.Vip.Id,
            ExtendsEntityId = StubPlatformApi.Vip.ExtendsEntityId,
            BasesIncomplete = true,
            DerivedIncomplete = true
        };

        return TypedResults.Ok(saved).ExecuteAsync(context);
    }

    private static object TypedRelationship() => new
    {
        type = "OneToMany",
        entityId = OrderId,
        schemaName = "orders",
        name = "Orders",
        description = "What they bought",
        reverseSchemaName = "buyer",
        reverseName = "Buyer",
        reverseDescription = ""
    };
}