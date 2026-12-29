namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class BffWithoutAddressTests : BffApiTestBase
{
    private protected override string? BaseUrl => null;

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_WithoutApiAddress_ReturnsServiceUnavailable(BffOperation operation)
    {
        // Act
        using var response = await Spa.SendAsync(operation.ToRequest());

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable, "SERVICE_UNAVAILABLE");
    }
}