namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class HealthEndpointTests
{
    private const string HealthPath = "/health";

    [TestCase(TestEnvironments.Testing)]
    [TestCase(TestEnvironments.Development)]
    public async Task GetHealth_WhenHostIsRunning_ReturnsOkWithoutForwarding(string environment)
    {
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(environment, devServer.Url);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(HealthPath);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }
}