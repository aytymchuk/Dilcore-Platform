using System.Text.Json.Nodes;

namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class DataClientSafeExtensionsTests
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
    public async Task SafeCreateRecordAsync_CreatedResponse_ReturnsOkResult()
    {
        // Arrange
        const string responseJson = """{"id":"01950000-0000-7000-8000-000000000001","eTag":"1","title":"Desk"}""";
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(HttpStatusCode.Created, "application/json", responseJson);

        // Act
        var result = await _client.SafeCreateRecordAsync("order", new JsonObject { ["title"] = "Desk" });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value["title"]?.GetValue<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task SafeCreateRecordAsync_ValidationProblem_ReturnsValidationError()
    {
        // Arrange
        RespondProblem(HttpStatusCode.BadRequest, ProblemDetailsConstants.DataValidationFailed, "The value must be a finite number.");

        // Act
        var result = await _client.SafeCreateRecordAsync("order", new JsonObject { ["total"] = "bad" });

        // Assert
        result.IsFailed.ShouldBeTrue();
        var apiError = result.Errors[0].ShouldBeOfType<ApiError>();
        apiError.StatusCode.ShouldBe(400);
        apiError.Code.ShouldBe(ProblemDetailsConstants.DataValidationFailed);
    }

    [Test]
    public async Task SafeCreateRecordAsync_NotFoundProblem_ReturnsNotFoundError()
    {
        // Arrange
        RespondProblem(HttpStatusCode.NotFound, ProblemDetailsConstants.NotFound, "Entity 'order' was not found.");

        // Act
        var result = await _client.SafeCreateRecordAsync("order", new JsonObject());

        // Assert
        result.IsFailed.ShouldBeTrue();
        var apiError = result.Errors[0].ShouldBeOfType<ApiError>();
        apiError.StatusCode.ShouldBe(404);
    }

    private void RespondProblem(HttpStatusCode status, string errorCode, string detail)
    {
        var problem = new { status = (int)status, title = "Error", detail, errorCode };
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(status, ProblemDetailsConstants.ContentType, JsonSerializer.Serialize(problem));
    }
}