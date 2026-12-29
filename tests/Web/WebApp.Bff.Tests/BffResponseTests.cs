using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The browser gets the fields the screens use, and nothing else the API says.</summary>
[TestFixture]
public class BffResponseTests : BffApiTestBase
{
    private const string Workspace = "{\"name\":\"Acme\",\"systemName\":\"acme\",\"description\":\"Rockets\"";

    private const string Details = Workspace + ",\"eTag\":\"638000000000000001\"}";

    [TestCase(
        "/bff/profile",
        "{\"id\":\"11111111-1111-1111-1111-111111111111\",\"email\":\"ada@example.com\"," +
        "\"firstName\":\"Ada\",\"lastName\":\"Lovelace\"}")]
    [TestCase("/bff/workspaces", "[" + Workspace + "}]")]
    [TestCase("/bff/workspaces/acme", Details)]
    [TestCase("/bff/workspaces/acme/permissions", "{\"tenant\":\"acme\",\"permissions\":[\"workspace.settings.update\"]}")]
    public async Task Get_Answer_HasOnlyTheFieldsOfTheScreen(string path, string expected)
    {
        // Act
        var body = await Spa.GetStringAsync(path);

        // Assert
        body.ShouldBe(expected);
    }

    [TestCase(1, "{\"id\":\"11111111-1111-1111-1111-111111111111\"}")]
    [TestCase(3, "{\"systemName\":\"acme\"}")]
    [TestCase(5, Details)]
    public async Task Send_Command_AnswersOnlyWhatTheScreenUses(int operation, string expected)
    {
        // Act
        using var response = await Spa.SendAsync(BffOperation.All[operation].ToRequest());

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldBe(expected);
    }

    [Test]
    public async Task Get_ApiAnswerWithAnExtraField_DoesNotPassItOn()
    {
        // Arrange
        Api.Respond = AnswerWithSecretAsync;

        // Act
        var body = await Spa.GetStringAsync("/bff/workspaces/acme");

        // Assert
        body.ShouldContain("Acme");
        body.ShouldNotContain("secret");
    }

    [Test]
    public async Task Get_ApiSetsCookiesAndHeaders_DoesNotPassThemOn()
    {
        // Arrange
        Api.Respond = DescribingItselfAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/workspaces/acme");

        // Assert
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        response.Headers.Contains("Server").ShouldBeFalse();
        response.Headers.Contains("X-Powered-By").ShouldBeFalse();
    }

    private static Task AnswerWithSecretAsync(HttpContext context)
    {
        var answer = new { name = "Acme", systemName = "acme", eTag = "1", storageSecret = "secret" };

        return context.Response.WriteAsJsonAsync(answer, JsonSerializerOptions.Web);
    }

    private static Task DescribingItselfAsync(HttpContext context)
    {
        context.Response.Headers.SetCookie = "api-session=1; Path=/";
        context.Response.Headers.CacheControl = "public, max-age=600";
        context.Response.Headers.Server = "platform-api";
        context.Response.Headers.XPoweredBy = "ASP.NET";

        return TypedResults.Ok(StubPlatformApi.Tenant).ExecuteAsync(context);
    }
}