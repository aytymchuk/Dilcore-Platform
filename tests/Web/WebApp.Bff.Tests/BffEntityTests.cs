using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>One entity: reading, creating, changing and deleting it, and what it can be based on.</summary>
[TestFixture]
public class BffEntityTests : BffApiTestBase
{
    private const string Path = "/bff/workspaces/acme/entities";
    private const string CustomerId = "33333333-3333-3333-3333-333333333333";
    private const string VipId = "55555555-5555-5555-5555-555555555555";
    private const string Definitions = "/blueprints/entity-definitions";

    private const string CustomerPage =
        "{\"id\":\"" + CustomerId + "\",\"eTag\":\"5\",\"schemaName\":\"customer\",\"name\":\"Customer\"," +
        "\"description\":\"People we sell to\",\"tags\":[\"sales\"],\"baseOnly\":true,\"fieldCount\":2," +
        "\"basedOn\":null,\"fields\":[" +
        "{\"schemaName\":\"name\",\"name\":\"Name\",\"type\":\"String\",\"description\":null,\"fields\":null}," +
        "{\"schemaName\":\"contact\",\"name\":\"Contact\",\"type\":\"Object\",\"description\":\"How to reach them\"," +
        "\"fields\":[{\"schemaName\":\"email\",\"name\":\"Email\",\"type\":\"String\",\"description\":null," +
        "\"fields\":null}]}],\"retiredFieldPaths\":[\"phone\"],";

    private const string CustomerRelationships =
        "\"relationships\":[" +
        "{\"schemaName\":\"orders\",\"type\":\"OneToMany\",\"entityId\":\"44444444-4444-4444-4444-444444444444\"," +
        "\"entityName\":\"Order\",\"name\":\"Orders\",\"description\":\"What they bought\"," +
        "\"reverseSchemaName\":\"buyer\",\"reverseName\":\"Buyer\",\"reverseDescription\":\"Who bought it\",\"leadsTo\":null}," +
        "{\"schemaName\":\"\",\"type\":\"\",\"entityId\":\"44444444-4444-4444-4444-444444444444\"," +
        "\"entityName\":\"Order\",\"name\":null,\"description\":null," +
        "\"reverseSchemaName\":null,\"reverseName\":null,\"reverseDescription\":null,\"leadsTo\":null}," +
        "{\"schemaName\":\"\",\"type\":\"\",\"entityId\":\"00000000-0000-0000-0000-000000000000\"," +
        "\"entityName\":null,\"name\":null,\"description\":null," +
        "\"reverseSchemaName\":null,\"reverseName\":null,\"reverseDescription\":null,\"leadsTo\":null}],\"connects\":[]," +
        "\"bases\":[],\"basesIncomplete\":false,\"derivedIncomplete\":false,\"derived\":[]}";

    [Test]
    public async Task Get_Entity_HasWhatItsPageShows()
    {
        // Act
        var body = await Spa.GetStringAsync($"{Path}/{CustomerId}");

        // Assert
        body.ShouldBe(CustomerPage + CustomerRelationships);
    }

    [Test]
    public async Task Get_EntityBasedOnAnother_NamesTheOtherOne()
    {
        // Act
        var body = await Spa.GetStringAsync($"{Path}/{VipId}");

        // Assert
        body.ShouldContain($"\"basedOn\":{{\"id\":\"{CustomerId}\",\"name\":\"Customer\"}}");
    }

    [Test]
    public async Task Get_EntityBasedOnAnother_PassesOnWhatItGets()
    {
        // Act
        var body = await Spa.GetStringAsync($"{Path}/{VipId}");

        // Assert
        body.ShouldContain(
            $"\"bases\":[{{\"id\":\"{CustomerId}\",\"name\":\"Customer\",\"fields\":[{{\"schemaName\":\"email\"," +
            "\"name\":\"Email\",\"type\":\"String\",\"description\":null,\"fields\":null}],\"relationships\":[{" +
            "\"schemaName\":\"orders\"");
        body.ShouldContain("\"basesIncomplete\":false,\"derivedIncomplete\":false,\"derived\":[{\"id\":\"66666666-6666-6666-6666-666666666666\",\"name\":\"Gold\",\"basedOnId\":\"11111111-1111-1111-1111-111111111111\",\"relationships\":[{\"schemaName\":\"payer\",\"name\":\"Payer\"}]}]");
    }

    [Test]
    public async Task Get_EntityWhoseBaseIsMissing_StillAnswers()
    {
        // Arrange
        Api.Respond = AnswerWithoutBaseAsync;

        // Act
        var body = await Spa.GetStringAsync($"{Path}/{VipId}");

        // Assert
        body.ShouldContain($"\"basedOn\":{{\"id\":\"{CustomerId}\",\"name\":\"\"}}");
        body.ShouldContain("\"bases\":[],\"basesIncomplete\":true");
        Api.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_UnknownEntity_ReturnsNotFound()
    {
        // Arrange
        Api.Respond = new ProblemAnswer(404, "NOT_FOUND", "Entity not found.").WriteAsync;

        // Act
        using var response = await Spa.GetAsync($"{Path}/{CustomerId}");

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Test]
    public async Task Post_Entity_SendsWhatWasTypedAndAnswersTheId()
    {
        // Arrange
        var typed = new { name = "Vip", schemaName = "vip", description = "Big", baseOnly = true, basedOn = CustomerId };

        // Act
        using var response = await Spa.PostAsJsonAsync(Path, typed);

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldBe($"{{\"id\":\"{VipId}\"}}");
        Api.Requests.ShouldHaveSingleItem().Body.ShouldBe(
            "{\"schemaName\":\"vip\",\"displayName\":\"Vip\",\"description\":\"Big\",\"isAbstract\":true," +
            $"\"extendsEntityId\":\"{CustomerId}\",\"fields\":[],\"references\":[],\"tags\":[]}}");
    }

    [Test]
    public async Task Put_Entity_LeavesTheFieldsOut()
    {
        // Arrange
        var typed = new { name = "Client", description = "New", tags = new[] { "crm" }, baseOnly = false, eTag = "5" };

        // Act
        using var response = await Spa.PutAsJsonAsync($"{Path}/{CustomerId}", typed);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Api.Requests.First().Body.ShouldBe(
            "{\"eTag\":\"5\",\"displayName\":\"Client\",\"description\":\"New\",\"isAbstract\":false," +
            "\"fields\":null,\"tags\":[\"crm\"]}");
    }

    [Test]
    public async Task Put_EntityWithFields_SendsTheWholeTree()
    {
        // Arrange
        var email = new { name = "Email", type = "String" };
        var contact = new { schemaName = "contact", name = "Contact", type = "Object", description = "Reach", fields = new[] { email } };
        var typed = new { name = "Client", eTag = "5", fields = new[] { contact } };

        // Act
        using var response = await Spa.PutAsJsonAsync($"{Path}/{CustomerId}", typed);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Api.Requests.First().Body.ShouldContain(
            "\"fields\":[{\"schemaName\":\"contact\",\"displayName\":\"Contact\",\"type\":\"Object\"," +
            "\"fields\":[{\"schemaName\":\"\",\"displayName\":\"Email\",\"type\":\"String\",\"fields\":null," +
            "\"description\":null}],\"description\":\"Reach\"}]");
    }

    [Test]
    public async Task Put_EntityWithNoFields_SendsAnEmptyList()
    {
        // Arrange
        var request = new { name = "Client", eTag = "5", fields = Array.Empty<object>() };

        // Act
        using var response = await Spa.PutAsJsonAsync($"{Path}/{CustomerId}", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Api.Requests.First().Body.ShouldContain("\"fields\":[]");
    }

    [TestCase("[null]")]
    [TestCase("[{\"name\":\"A\",\"type\":\"Object\",\"fields\":[null]}]")]
    public async Task Put_EntityWithANullField_IsRefused(string fields)
    {
        // Arrange
        using var content = new StringContent(
            $"{{\"name\":\"Client\",\"eTag\":\"5\",\"fields\":{fields}}}", Encoding.UTF8, "application/json");

        // Act
        using var response = await Spa.PutAsync($"{Path}/{CustomerId}", content);

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Put_RejectedField_KeepsWhereItIs()
    {
        // Arrange
        Api.Respond = AnswerRejectedFieldAsync;

        // Act
        using var response = await Spa.PutAsJsonAsync($"{Path}/{CustomerId}", new { name = "Client", eTag = "5" });

        // Assert
        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        problem.GetProperty("errors").GetRawText().ShouldBe("{\"fields[2].fields[0]\":[\"Taken.\"]}");
    }

    [Test]
    public async Task Delete_Entity_AnswersItsId()
    {
        // Act
        using var response = await Spa.DeleteAsync($"{Path}/{CustomerId}");

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldBe($"{{\"id\":\"{CustomerId}\"}}");
    }

    [Test]
    public async Task Delete_BlockedEntity_PassesOnWhatIsInTheWay()
    {
        // Arrange
        Api.Respond = AnswerBlockedAsync;

        // Act
        using var response = await Spa.DeleteAsync($"{Path}/{CustomerId}");

        // Assert
        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "CONFLICT");
        problem.GetProperty("blockers").GetRawText().ShouldBe(
            $"{{\"total\":11,\"items\":[{{\"id\":\"{VipId}\",\"name\":\"Vip\",\"kind\":\"basedOn\"," +
            "\"relatedId\":null,\"relatedName\":null}]}");
    }

    [Test]
    public async Task Post_TakenSchemaName_KeepsItsCodeAndText()
    {
        // Arrange
        Api.Respond = new ProblemAnswer(409, "ENTITY_SCHEMA_NAME_TAKEN", "Taken.").WriteAsync;

        // Act
        using var response = await Spa.PostAsJsonAsync(Path, new { name = "Vip" });

        // Assert
        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "ENTITY_SCHEMA_NAME_TAKEN");
        problem.GetProperty("detail").GetString().ShouldBe("Taken.");
        problem.TryGetProperty("blockers", out _).ShouldBeFalse();
    }

    [Test]
    public async Task Get_Bases_CountsTheFieldsEachOneBrings()
    {
        // Arrange
        Api.Respond = AnswerTwoPagesAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/workspaces/acme/entity-bases");

        // Assert
        var items = (await response.ReadJsonAsync()).GetProperty("items").EnumerateArray().Select(RawText).ToList();
        items.Count.ShouldBe(101);
        items.ShouldContain($"{{\"id\":\"{VipId}\",\"name\":\"Vip\",\"fieldCount\":3}}");
        Api.Requests.Select(QueryOf).ShouldBe(["?skip=0&take=100", "?skip=100&take=100"]);
    }

    private static Task AnswerWithoutBaseAsync(HttpContext context)
    {
        var entity = new EntityDefinitionDto
        {
            Id = StubPlatformApi.Vip.Id,
            ExtendsEntityId = StubPlatformApi.Vip.ExtendsEntityId,
            BasesIncomplete = true
        };

        return context.Response.WriteAsJsonAsync(entity, JsonSerializerOptions.Web);
    }

    private static string RawText(JsonElement element) => element.GetRawText();

    private static string QueryOf(StubRequest request) => request.Query;

    // A full first page, and the entity Vip is based on only on the second one.
    private static Task AnswerTwoPagesAsync(HttpContext context)
    {
        List<EntityDefinitionDto> first = [.. Enumerable.Range(1, 99).Select(Filler), StubPlatformApi.Vip];
        var items = context.Request.Query["skip"] == "0" ? first : StubPlatformApi.Entities.Items.ToList();
        var page = new PagedResult<EntityDefinitionDto> { Items = items, TotalCount = 101 };

        return context.Response.WriteAsJsonAsync(page, JsonSerializerOptions.Web);
    }

    private static EntityDefinitionDto Filler(int number) =>
        new() { Id = new Guid(number, 0, 0, new byte[8]), DisplayName = $"Filler {number}" };

    private static Task AnswerRejectedFieldAsync(HttpContext context)
    {
        var errors = new Dictionary<string, string[]> { ["fields[2].fields[0]"] = ["Taken."] };
        var problem = new { errorCode = "VALIDATION_ERROR", detail = "Taken.", errors };
        context.Response.StatusCode = StatusCodes.Status400BadRequest;

        return context.Response.WriteAsJsonAsync(problem, JsonSerializerOptions.Web, "application/problem+json");
    }

    private static Task AnswerBlockedAsync(HttpContext context)
    {
        var item = new { id = VipId, name = "Vip", kind = "basedOn", secret = "internal" };
        var problem = new { errorCode = "CONFLICT", detail = "Blocked.", blockers = new { total = 11, items = new[] { item } } };
        context.Response.StatusCode = StatusCodes.Status409Conflict;

        return context.Response.WriteAsJsonAsync(problem, JsonSerializerOptions.Web, "application/problem+json");
    }
}