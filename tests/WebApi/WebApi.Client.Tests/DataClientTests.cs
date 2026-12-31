using System.Text.Json.Nodes;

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
        _client = Refit.RestService.For<IDataClient>(httpClient);
    }

    [TearDown]
    public void TearDown()
    {
        _mockHttp.Dispose();
    }

    [Test]
    public async Task CreateRecordAsync_ValidPayload_ReturnsCreatedJsonObject()
    {
        // Arrange
        const string responseJson = """{"id":"01950000-0000-7000-8000-000000000001","eTag":"1","title":"Desk"}""";
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(HttpStatusCode.Created, "application/json", responseJson);
        var payload = new JsonObject { ["title"] = "Desk" };

        // Act
        var created = await _client.CreateRecordAsync("order", payload);

        // Assert
        created["eTag"]?.GetValue<string>().ShouldBe("1");
        created["title"]?.GetValue<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task CreateRecordAsync_DuplicateId_ThrowsApiException()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(HttpStatusCode.Conflict);
        var payload = new JsonObject { ["title"] = "Desk" };

        // Act & Assert
        await Should.ThrowAsync<Refit.ApiException>(CreateAsync);

        Task<JsonObject> CreateAsync() => _client.CreateRecordAsync("order", payload);
    }
}