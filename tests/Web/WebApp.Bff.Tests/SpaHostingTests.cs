namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class SpaHostingTests
{
    private const string UnusedDevServerUrl = "http://127.0.0.1:1";

    private TestWebRoot _webRoot = null!;
    private BffFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _webRoot = new TestWebRoot();
        _factory = new BffFactory(TestEnvironments.Testing, UnusedDevServerUrl, _webRoot.Path);
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        _webRoot.Dispose();
    }

    [TestCase("/")]
    [TestCase("/workspaces/acme")]
    [TestCase("/unknown-page")]
    [TestCase("/index.html")]
    public async Task GetPage_OutsideDevelopment_ReturnsUncachedIndex(string path)
    {
        // Act
        using var response = await _client.GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoCache.ShouldBeTrue();
        (await response.Content.ReadAsStringAsync()).ShouldBe(TestWebRoot.IndexHtml);
    }

    [Test]
    public async Task GetAsset_OutsideDevelopment_ReturnsFileCachedForLong()
    {
        // Act
        using var response = await _client.GetAsync(TestWebRoot.AssetPath);

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldBe(TestWebRoot.AssetBody);
        response.Headers.CacheControl!.ToString().ShouldBe("public, max-age=31536000, immutable");
    }

    [TestCase("/api")]
    [TestCase("/api/users/me")]
    [TestCase("/api/file.js")]
    [TestCase("/bff/session")]
    [TestCase("/assets/missing.js")]
    public async Task Get_ReservedOrMissingPath_ReturnsNotFound(string path)
    {
        // Act
        using var response = await _client.GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Post_AppRoute_DoesNotReturnIndex()
    {
        // Act
        using var response = await _client.PostAsync("/workspaces/acme", null);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
    }
}