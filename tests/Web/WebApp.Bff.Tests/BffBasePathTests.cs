namespace Dilcore.WebApp.Bff.Tests;

/// <summary>An API behind a path keeps it in every call.</summary>
[TestFixture]
public class BffBasePathTests : BffApiTestBase
{
    private protected override string? BaseUrl => $"{Api.Url}/platform";

    [Test]
    public async Task Get_ApiAddressWithAPath_KeepsIt()
    {
        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        Api.Requests.ShouldHaveSingleItem().Path.ShouldBe("/platform/users/me");
    }
}