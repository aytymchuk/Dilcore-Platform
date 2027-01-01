using Newtonsoft.Json.Linq;

namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class DataClientTests
{
    private const string BaseUrl = "https://api.example.com";
    private const string OrdersPath = "https://api.example.com/data/order";

    private MockHttpMessageHandler _mockHttp = null!;
    private IDataClient _client = null!;

    [SetUp]
    public void Setup()
    {
        _mockHttp = new MockHttpMessageHandler();
        var httpClient = _mockHttp.ToHttpClient();
        httpClient.BaseAddress = new Uri(BaseUrl);
        _client = Refit.RestService.For<IDataClient>(httpClient, ServiceCollectionExtensions.CreateDataRefitSettings());
    }

    [TearDown]
    public void TearDown()
    {
        _mockHttp.Dispose();
    }

    [Test]
    public async Task CreateRecordAsync_ValidPayload_ReturnsCreatedJObject()
    {
        // Arrange
        const string responseJson = """{"id":"01950000-0000-7000-8000-000000000001","eTag":"1","title":"Desk"}""";
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(HttpStatusCode.Created, "application/json", responseJson);
        var payload = new JObject { ["title"] = "Desk" };

        // Act
        var created = await _client.CreateRecordAsync("order", payload);

        // Assert
        created["eTag"]?.Value<string>().ShouldBe("1");
        created["title"]?.Value<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task GetRecordAsync_FoundRecord_ReturnsTheJObjectAsSent()
    {
        // Arrange
        var id = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        const string responseJson = """{"id":"01950000-0000-7000-8000-000000000001","since":"2026-05-01T10:00:00Z"}""";
        _mockHttp.When(HttpMethod.Get, $"{OrdersPath}/{id:D}")
            .Respond(HttpStatusCode.OK, "application/json", responseJson);

        // Act
        var record = await _client.GetRecordAsync("order", id);

        // Assert
        record.ToString(Newtonsoft.Json.Formatting.None).ShouldBe(responseJson);
    }

    [Test]
    public async Task UpdateRecordAsync_ValidChanges_PatchesTheRecordAndReturnsIt()
    {
        // Arrange
        var id = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        _mockHttp.Expect(HttpMethod.Patch, $"{OrdersPath}/{id:D}")
            .WithContent("""{"eTag":"1","title":"Desk"}""")
            .Respond(HttpStatusCode.OK, "application/json", """{"eTag":"2","title":"Desk"}""");
        var changes = new JObject { ["eTag"] = "1", ["title"] = "Desk" };

        // Act
        var updated = await _client.UpdateRecordAsync("order", id, changes);

        // Assert
        updated["eTag"]?.Value<string>().ShouldBe("2");
        _mockHttp.VerifyNoOutstandingExpectation();
    }

    [Test]
    public async Task DeleteRecordAsync_WithAnETag_DeletesTheRecord()
    {
        // Arrange
        var id = Guid.ParseExact("01950000-0000-7000-8000-000000000001", "D");
        _mockHttp.Expect(HttpMethod.Delete, $"{OrdersPath}/{id:D}")
            .WithExactQueryString("eTag=1")
            .Respond(HttpStatusCode.NoContent);

        // Act
        await _client.DeleteRecordAsync("order", id, "1");

        // Assert
        _mockHttp.VerifyNoOutstandingExpectation();
    }

    [Test]
    public async Task CreateRecordAsync_DuplicateId_ThrowsApiException()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(HttpStatusCode.Conflict);
        var payload = new JObject { ["title"] = "Desk" };

        // Act & Assert
        await Should.ThrowAsync<Refit.ApiException>(CreateAsync);

        Task<JObject> CreateAsync() => _client.CreateRecordAsync("order", payload);
    }
}