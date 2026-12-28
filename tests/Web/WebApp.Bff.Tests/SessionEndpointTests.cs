using System.Text.Json;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SessionEndpointTests : SignInTestBase
{
    [Test]
    public async Task GetSession_WithoutSession_ReturnsUnauthorized()
    {
        // Act
        using var response = await Host.GetSessionAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetSession_SignedIn_ReturnsOnlyProfileClaims()
    {
        // Arrange
        using var signIn = await Host.SignInAsync();

        // Act
        using var response = await Host.GetSessionAsync();

        // Assert
        var body = JsonElement.Parse(await response.Content.ReadAsStringAsync());
        body.EnumerateObject().Select(Name).ShouldBe(["name", "email", "firstName", "lastName"]);
        body.GetProperty("name").GetString().ShouldBe("Ada Lovelace");
        body.GetProperty("email").GetString().ShouldBe("ada@example.com");
        body.GetProperty("firstName").GetString().ShouldBe("Ada");
        body.GetProperty("lastName").GetString().ShouldBe("Lovelace");
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
    }

    private static string Name(JsonProperty property) => property.Name;
}