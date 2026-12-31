using Dilcore.Blueprints.Contracts;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The list of entities holds what a row shows, and asks the API for one page of it.</summary>
[TestFixture]
public class BffEntitiesTests : BffApiTestBase
{
    private const string Path = "/bff/workspaces/acme/entities";

    private const string Customer =
        "{\"id\":\"33333333-3333-3333-3333-333333333333\",\"schemaName\":\"customer\",\"name\":\"Customer\"," +
        "\"description\":\"People we sell to\",\"tags\":[\"sales\"],\"fieldCount\":2," +
        "\"connectsTo\":[\"Order\",\"address\"],\"connects\":[],\"baseOnly\":true,\"baseFor\":[\"Person\",\"Company\"]}";

    [Test]
    public async Task Get_Entities_HasOnlyWhatARowShows()
    {
        // Act
        var body = await Spa.GetStringAsync(Path);

        // Assert
        body.ShouldBe("{\"items\":[" + Customer + "],\"totalCount\":21,\"pageSize\":20,\"hasEntities\":true}");
    }

    [TestCase("", 0)]
    [TestCase("?page=1", 0)]
    [TestCase("?page=3", 40)]
    [TestCase("?page=0", 0)]
    [TestCase("?page=-2", 0)]
    [TestCase("?page=two", 0)]
    [TestCase("?page=2147483647", 2147483620)]
    public async Task Get_Entities_AsksTheApiForThatPage(string query, int skip)
    {
        // Act
        await Spa.GetStringAsync(Path + query);

        // Assert
        Api.Requests.Last().Query.ShouldBe($"?skip={skip}&take=20");
    }

    [TestCase("?search=ferry%20%26%20co", "?skip=0&take=20&search=ferry%20%26%20co")]
    [TestCase("?tag=sales&tag=stock", "?skip=0&take=20&tags=sales%2Cstock")]
    [TestCase("?baseOnly=true&page=2", "?skip=20&take=20&isAbstract=True")]
    [TestCase("?search=%20&tag=&baseOnly=no", "?skip=0&take=20")]
    public async Task Get_Entities_AsksTheApiForWhatTheAddressFilters(string query, string asked)
    {
        // Act
        await Spa.GetStringAsync(Path + query);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Query.ShouldBe(asked);
    }

    [TestCase(0, false)]
    [TestCase(3, true)]
    public async Task Get_Entities_FilteredToNone_SaysWhetherTheWorkspaceHasAny(int inAll, bool hasEntities)
    {
        // Arrange
        Api.Respond = NoneFoundAmong(inAll);

        // Act
        var body = await Spa.GetStringAsync(Path + "?search=zzz");

        // Assert
        body.ShouldBe($"{{\"items\":[],\"totalCount\":0,\"pageSize\":20,\"hasEntities\":{(hasEntities ? "true" : "false")}}}");
        Api.Requests.Last().Query.ShouldBe("?skip=0&take=1");
    }

    [Test]
    public async Task Get_Entities_WhenThereAreNone_AsksOnce()
    {
        // Arrange
        Api.Respond = NoneFoundAmong(0);

        // Act
        var body = await Spa.GetStringAsync(Path);

        // Assert
        body.ShouldContain("\"hasEntities\":false");
        Api.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_EntityTags_AnswersTheTagsOfTheWorkspace()
    {
        // Act
        var body = await Spa.GetStringAsync("/bff/workspaces/acme/entity-tags");

        // Assert
        body.ShouldBe("{\"tags\":[\"sales\",\"stock\"]}");
    }

    // Nothing matches a search or filter, out of so many entities in all.
    private static RequestDelegate NoneFoundAmong(int inAll)
    {
        return AnswerAsync;

        Task AnswerAsync(HttpContext context) => AnswerNoneFoundAsync(context, inAll);
    }

    private static Task AnswerNoneFoundAsync(HttpContext context, int inAll)
    {
        var isFiltered = context.Request.Query.ContainsKey("search");
        var found = new PagedResult<EntityDefinitionDto> { TotalCount = isFiltered ? 0 : inAll };

        return TypedResults.Ok(found).ExecuteAsync(context);
    }
}