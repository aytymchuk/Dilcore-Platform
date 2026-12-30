namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The list of entities holds what a row shows, and asks the API for one page of it.</summary>
[TestFixture]
public class BffEntitiesTests : BffApiTestBase
{
    private const string Path = "/bff/workspaces/acme/entities";

    private const string Customer =
        "{\"id\":\"33333333-3333-3333-3333-333333333333\",\"schemaName\":\"customer\",\"name\":\"Customer\"," +
        "\"description\":\"People we sell to\",\"tags\":[\"sales\"],\"fieldCount\":2," +
        "\"connectsTo\":[\"Order\",\"address\"],\"connects\":[],\"baseOnly\":true}";

    [Test]
    public async Task Get_Entities_HasOnlyWhatARowShows()
    {
        // Act
        var body = await Spa.GetStringAsync(Path);

        // Assert
        body.ShouldBe("{\"items\":[" + Customer + "],\"totalCount\":21,\"pageSize\":20}");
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
}