namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SpaDevServerForwardingTests
{
    [TestCase("/")]
    [TestCase("/workspaces/acme")]
    [TestCase("/src/app/main.tsx")]
    public async Task GetPage_WithDevServerUrl_ForwardsToDevServer(string path)
    {
        await using var devServer = await StubDevServer.StartAsync();
        await using var factory = new BffFactory(TestEnvironments.Development, devServer.Url);
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync(path);

        body.ShouldBe(StubDevServer.BodyPrefix + path);
    }

    [Test]
    public async Task GetPage_InDevelopmentWithoutDevServerUrl_ServesBuiltFiles()
    {
        // Arrange
        using var webRoot = new TestWebRoot();
        await using var factory = new BffFactory(TestEnvironments.Development, webRoot: webRoot.Path);
        using var client = factory.CreateClient();

        // Act
        var body = await client.GetStringAsync("/");

        // Assert
        body.ShouldBe(TestWebRoot.IndexHtml);
    }
}