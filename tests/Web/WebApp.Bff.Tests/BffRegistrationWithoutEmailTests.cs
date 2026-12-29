using System.Net.Http.Json;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A session without an email claim leaves the address to the person.</summary>
[TestFixture("")]
[TestFixture("  ")]
[TestFixture(null)]
public class BffRegistrationWithoutEmailTests(string? claim) : BffApiTestBase
{
    private protected override string? Email => claim;

    [Test]
    public async Task Post_Registration_TakesTheTypedEmail()
    {
        // Arrange
        var body = new { email = "grace@example.com", firstName = "Grace", lastName = "Hopper" };

        // Act
        using var response = await Spa.PostAsJsonAsync("/bff/profile", body);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Body.ShouldContain("\"email\":\"grace@example.com\"");
    }
}