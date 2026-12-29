using System.Net.Http.Json;
using System.Text;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>What the BFF sends the API is its own, not what the browser sent.</summary>
[TestFixture]
public class BffRequestTests : BffApiTestBase
{
    [Test]
    public async Task Get_Workspace_SendsTheTenantOfTheAddress()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/workspaces/acme");
        request.Headers.Add("x-tenant", "other");

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Headers["x-tenant"].ShouldBe("acme");
    }

    [TestCase("Authorization", "Bearer from-the-browser")]
    [TestCase("Cookie", "extra=1")]
    [TestCase("x-tenant", "other")]
    [TestCase("X-Forwarded-Host", "evil.example.com")]
    public async Task Get_WithBrowserHeader_DoesNotSendItOn(string name, string value)
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/profile");
        request.Headers.TryAddWithoutValidation(name, value);

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        var headers = Api.Requests.ShouldHaveSingleItem().Headers;
        headers.GetValueOrDefault(name, string.Empty).ShouldNotContain(value);
        headers.ContainsKey("Cookie").ShouldBeFalse();
        headers.ContainsKey("x-tenant").ShouldBeFalse();
    }

    [TestCase("/bff/workspaces/caf%C3%A9")]
    [TestCase("/bff/workspaces/a%0Ab/permissions")]
    public async Task Get_NameNoWorkspaceCanHave_IsNotAskedAbout(string path)
    {
        // Act
        using var response = await Spa.GetAsync(path);

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "TENANT_NOT_RESOLVED");
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Post_Registration_TakesTheEmailOfTheSession()
    {
        // Arrange
        var body = new { email = "eve@example.com", firstName = "Ada", lastName = "Lovelace" };

        // Act
        using var response = await Spa.PostAsJsonAsync("/bff/profile", body);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Body
            .ShouldBe("{\"email\":\"ada@example.com\",\"firstName\":\"Ada\",\"lastName\":\"Lovelace\"}");
    }

    [Test]
    public async Task Put_Workspace_SendsTheVersionItIsBasedOn()
    {
        // Arrange
        var body = new { name = "Acme", description = "New", eTag = "638000000000000001" };

        // Act
        using var response = await Spa.PutAsJsonAsync("/bff/workspaces/acme", body);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Body
            .ShouldBe("{\"name\":\"Acme\",\"description\":\"New\",\"eTag\":\"638000000000000001\"}");
    }

    [TestCase("{", "application/json")]
    [TestCase("null", "application/json")]
    [TestCase("name=Acme", "application/x-www-form-urlencoded")]
    public async Task Post_UnreadableBody_ReturnsInvalidRequest(string body, string type)
    {
        // Act
        using var response = await Spa.PostAsync("/bff/workspaces", new StringContent(body, Encoding.UTF8, type));

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Api.Requests.ShouldBeEmpty();
    }

    [Test]
    public async Task Get_AfterTheAccessTokenExpires_SendsTheNewOne()
    {
        // Arrange
        Host.Time.Advance(TimeSpan.FromHours(2));

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        Api.Requests.ShouldHaveSingleItem().Headers["Authorization"].ShouldBe("Bearer access-token-2");
    }
}