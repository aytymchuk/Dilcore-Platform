using Newtonsoft.Json.Linq;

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
        _client = Refit.RestService.For<IDataClient>(httpClient, ServiceCollectionExtensions.CreateDataRefitSettings());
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
        var result = await _client.SafeCreateRecordAsync("order", new JObject { ["title"] = "Desk" });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value["title"]?.Value<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task SafeCreateRecordAsync_ValidationProblem_ReturnsValidationError()
    {
        // Arrange
        RespondProblem(HttpStatusCode.BadRequest, ProblemDetailsConstants.DataValidationFailed, "The value must be a finite number.");

        // Act
        var result = await _client.SafeCreateRecordAsync("order", new JObject { ["total"] = "bad" });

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
        var result = await _client.SafeCreateRecordAsync("order", new JObject());

        // Assert
        result.IsFailed.ShouldBeTrue();
        var apiError = result.Errors[0].ShouldBeOfType<ApiError>();
        apiError.StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task SafeGetRecordAsync_FoundRecord_ReturnsOkResult()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        _mockHttp.When(HttpMethod.Get, $"{OrdersPath}/{id}")
            .Respond(HttpStatusCode.OK, "application/json", """{"title":"Desk"}""");

        // Act
        var result = await _client.SafeGetRecordAsync("order", id);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value["title"]?.Value<string>().ShouldBe("Desk");
    }

    [Test]
    public async Task SafeGetRecordAsync_NotFoundProblem_ReturnsNotFoundError()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        _mockHttp.When(HttpMethod.Get, $"{OrdersPath}/{id}")
            .Respond(HttpStatusCode.NotFound, ProblemDetailsConstants.ContentType, """{"status":404}""");

        // Act
        var result = await _client.SafeGetRecordAsync("order", id);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ApiError>().StatusCode.ShouldBe(404);
    }

    [Test]
    public async Task SafeUpdateRecordAsync_ConflictProblem_ReturnsAnErrorWithStatus409()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        _mockHttp.When(HttpMethod.Patch, $"{OrdersPath}/{id}")
            .Respond(HttpStatusCode.Conflict, ProblemDetailsConstants.ContentType, """{"status":409}""");

        // Act
        var result = await _client.SafeUpdateRecordAsync("order", id, new JObject { ["eTag"] = "1" });

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ApiError>().StatusCode.ShouldBe(409);
    }

    [Test]
    public async Task SafeDeleteRecordAsync_NoContent_Succeeds()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        _mockHttp.When(HttpMethod.Delete, $"{OrdersPath}/{id}").Respond(HttpStatusCode.NoContent);

        // Act
        var result = await _client.SafeDeleteRecordAsync("order", id, "1");

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Test]
    public async Task SafeDeleteRecordAsync_ConflictProblem_ReturnsAnErrorWithStatus409()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        _mockHttp.When(HttpMethod.Delete, $"{OrdersPath}/{id}")
            .Respond(HttpStatusCode.Conflict, ProblemDetailsConstants.ContentType, """{"status":409}""");

        // Act
        var result = await _client.SafeDeleteRecordAsync("order", id, "1");

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors[0].ShouldBeOfType<ApiError>().StatusCode.ShouldBe(409);
    }

    private void RespondProblem(HttpStatusCode status, string errorCode, string detail)
    {
        var problem = new { status = (int)status, title = "Error", detail, errorCode };
        _mockHttp.When(HttpMethod.Post, OrdersPath)
            .Respond(status, ProblemDetailsConstants.ContentType, JsonSerializer.Serialize(problem));
    }
}