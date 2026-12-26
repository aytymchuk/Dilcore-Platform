namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SpaDevServerForwardingTests
{
    [TestCase("/")]
    [TestCase("/workspaces/acme")]
    [TestCase("/src/app/main.tsx")]
    public async Task GetPage_InDevelopment_ForwardsToDevServer(string path)
    {
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(TestEnvironments.Development, devServer.Url);
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync(path);

        body.ShouldBe(StubDevServer.BodyPrefix + path);
    }

    [Test]
    public async Task GetPage_OutsideDevelopment_ReturnsNotFound()
    {
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(TestEnvironments.Testing, devServer.Url);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}