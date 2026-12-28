namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class ApiProxyWithoutAddressTests : ApiProxyTestBase
{
    private protected override string? BaseUrl => null;

    [Test]
    public async Task Get_WithoutApiAddress_ReturnsServiceUnavailable()
    {
        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }
}