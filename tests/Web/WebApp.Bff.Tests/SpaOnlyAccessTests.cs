namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SpaOnlyAccessTests : SignInTestBase
{
    [TestCase("/bff/session", "cross-site", true)]
    [TestCase("/bff/session", "same-site", true)]
    [TestCase("/bff/session", "none", true)]
    [TestCase("/bff/session", null, true)]
    [TestCase("/bff/session", "same-origin", false)]
    [TestCase("/bff/login", "cross-site", false)]
    [TestCase("/bff/login", null, false)]
    [TestCase("/bff/logout", "cross-site", false)]
    [TestCase("/bff/logout", "none", false)]
    public async Task Get_NotFromTheSpa_ReturnsForbidden(string path, string? site, bool csrf)
    {
        // Act
        using var response = await Host.SendAsync(path, site, csrf);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [TestCase("same-origin")]
    [TestCase("none")]
    public async Task Login_FromTheAppOrTypedAddress_Redirects(string site)
    {
        // Act
        using var response = await Host.SendAsync("/bff/login", site);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    }
}