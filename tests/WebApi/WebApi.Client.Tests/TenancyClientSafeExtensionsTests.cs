using Dilcore.Tenancy.Contracts.Tenants;
using Dilcore.Tenancy.Contracts.Tenants.Create;
using Dilcore.Tenancy.Contracts.Tenants.Update;

namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class TenancyClientSafeExtensionsTests
{
    private MockHttpMessageHandler _mockHttp = null!;
    private HttpClient _httpClient = null!;
    private ITenancyClient _client = null!;

    [SetUp]
    public void Setup()
    {
        _mockHttp = new MockHttpMessageHandler();
        _httpClient = _mockHttp.ToHttpClient();
        _httpClient.BaseAddress = new Uri("https://api.example.com");

        _client = Refit.RestService.For<ITenancyClient>(_httpClient);
    }

    [TearDown]
    public void TearDown()
    {
        _httpClient.Dispose();
        _mockHttp.Dispose();
    }

    #region SafeCreateTenantAsync Tests

    [Test]
    public async Task SafeCreateTenantAsync_ShouldReturnSuccess_WhenApiReturnsOk()
    {
        // Arrange
        RespondJson(HttpMethod.Post, "/tenants", CreateTenant("Test Tenant", "test-tenant", "Test Tenant Description"));

        // Act
        var result = await _client.SafeCreateTenantAsync(CreateRequest("Test Tenant", "Test Tenant Description"));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.SystemName.ShouldBe("test-tenant");
        result.Value.Name.ShouldBe("Test Tenant");
    }

    [Test]
    public async Task SafeCreateTenantAsync_ShouldReturnFailure_WhenConflict()
    {
        // Arrange
        RespondProblem(HttpMethod.Post, "/tenants", HttpStatusCode.Conflict, CreateConflictProblem());

        // Act
        var result = await _client.SafeCreateTenantAsync(CreateRequest("Test Tenant", "Test Tenant Description"));

        // Assert
        var error = AssertFailedApiError(result, 409, "TENANT_ALREADY_EXISTS", ErrorType.Conflict);
        error.Message.ShouldBe("A tenant with slug 'existing-tenant' already exists.");
        error.TraceId.ShouldBe("00-tenant-conflict-01");
    }

    [Test]
    public async Task SafeCreateTenantAsync_ShouldReturnFailure_WhenValidationError()
    {
        // Arrange
        RespondProblem(HttpMethod.Post, "/tenants", HttpStatusCode.UnprocessableEntity, CreateValidationProblem());

        // Act
        var result = await _client.SafeCreateTenantAsync(CreateRequest("", ""));

        // Assert
        AssertFailedApiError(result, 422, "VALIDATION_ERROR", ErrorType.Validation);
    }

    #endregion

    #region SafeUpdateTenantAsync Tests

    [Test]
    public async Task SafeUpdateTenantAsync_ShouldSendTheETagAsText_AndReadIt()
    {
        // Arrange
        _mockHttp.Expect(HttpMethod.Put, "https://api.example.com/tenants/current")
            .WithPartialContent("\"eTag\":\"6917529027641081857\"")
            .Respond("application/json", """{"name":"New name","systemName":"test-tenant","eTag":"-5"}""");
        var request = new UpdateTenantDto { Name = "New name", ETag = 6917529027641081857 };

        // Act
        var result = await _client.SafeUpdateTenantAsync(request);

        // Assert
        _mockHttp.VerifyNoOutstandingExpectation();
        result.Value.ETag.ShouldBe(-5);
    }

    #endregion

    #region SafeGetTenantAsync Tests

    [Test]
    public async Task SafeGetTenantAsync_ShouldReturnSuccess_WhenTenantExists()
    {
        // Arrange
        RespondJson(HttpMethod.Get, "/tenants/current", CreateTenant("Current Tenant Display", "current-tenant", "Current tenant description"));

        // Act
        var result = await _client.SafeGetTenantAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.SystemName.ShouldBe("current-tenant");
        result.Value.Name.ShouldBe("Current Tenant Display");
    }

    [Test]
    public async Task SafeGetTenantAsync_ShouldReturnFailure_WhenNotFound()
    {
        // Arrange
        RespondProblem(HttpMethod.Get, "/tenants/current", HttpStatusCode.NotFound, CreateNotFoundProblem());

        // Act
        var result = await _client.SafeGetTenantAsync();

        // Assert
        var error = AssertFailedApiError(result, 404, "TENANT_NOT_FOUND", ErrorType.NotFound);
        error.Message.ShouldBe("The requested tenant could not be found.");
        error.TraceId.ShouldBe("00-tenant-notfound-01");
    }

    [Test]
    public async Task SafeGetTenantAsync_ShouldReturnFailure_WhenUnauthorized()
    {
        // Arrange
        RespondProblem(HttpMethod.Get, "/tenants/current", HttpStatusCode.Unauthorized, CreateUnauthorizedProblem());

        // Act
        var result = await _client.SafeGetTenantAsync();

        // Assert
        AssertFailedApiError(result, 401, "UNAUTHORIZED", ErrorType.Unauthorized);
    }

    [Test]
    public async Task SafeGetTenantAsync_ShouldReturnFailure_WhenServiceUnavailable()
    {
        // Arrange
        RespondProblem(HttpMethod.Get, "/tenants/current", HttpStatusCode.ServiceUnavailable, CreateUnavailableProblem());

        // Act
        var result = await _client.SafeGetTenantAsync();

        // Assert
        AssertFailedApiError(result, 503, "TIMEOUT", ErrorType.Unexpected);
    }

    #endregion

    #region Network Error Tests

    [Test]
    public async Task SafeCreateTenantAsync_ShouldReturnFailure_OnNetworkError()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Post, "https://api.example.com/tenants")
            .Throw(new HttpRequestException("Connection refused"));

        // Act
        var result = await _client.SafeCreateTenantAsync(CreateRequest("Test Tenant", "Test tenant for unit tests"));

        // Assert
        AssertFailedApiError(result, 503, "NETWORK_ERROR", ErrorType.Unexpected);
    }

    [Test]
    public async Task SafeGetTenantAsync_ShouldReturnFailure_OnTimeout()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, "https://api.example.com/tenants/current")
            .Throw(new TaskCanceledException("Operation timed out"));

        // Act
        var result = await _client.SafeGetTenantAsync();

        // Assert
        AssertFailedApiError(result, 408, "TIMEOUT", ErrorType.Unexpected);
    }

    [Test]
    public async Task SafeGetTenantAsync_ShouldReturnFailure_OnCancellation()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();
        _mockHttp.When(HttpMethod.Get, "https://api.example.com/tenants/current")
            .Throw(new TaskCanceledException("The API request was cancelled.", null, cts.Token));

        // Act
        var result = await _client.SafeGetTenantAsync();

        // Assert
        AssertFailedApiError(result, 400, "CANCELLED", ErrorType.Unexpected);
    }

    #endregion

    private void RespondJson(HttpMethod method, string path, object payload)
    {
        _mockHttp.When(method, $"https://api.example.com{path}")
            .Respond("application/json", JsonSerializer.Serialize(payload));
    }

    private void RespondProblem(HttpMethod method, string path, HttpStatusCode statusCode, object problemDetails)
    {
        _mockHttp.When(method, $"https://api.example.com{path}")
            .Respond(statusCode, "application/problem+json", JsonSerializer.Serialize(problemDetails));
    }

    private static CreateTenantDto CreateRequest(string name, string description)
    {
        return new CreateTenantDto { Name = name, Description = description };
    }

    private static TenantDto CreateTenant(string name, string systemName, string description)
    {
        return new TenantDto
        {
            Name = name,
            SystemName = systemName,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static ApiError AssertFailedApiError<T>(FluentResults.Result<T> result, int statusCode, string code, ErrorType type)
    {
        result.IsFailed.ShouldBeTrue();
        var error = result.Errors.First().ShouldBeOfType<ApiError>();
        error.StatusCode.ShouldBe(statusCode);
        error.Code.ShouldBe(code);
        error.Type.ShouldBe(type);
        return error;
    }

    private static object CreateConflictProblem() => new
    {
        type = "https://api.dilcore.com/errors/conflict",
        title = "Tenant Already Exists",
        status = 409,
        detail = "A tenant with slug 'existing-tenant' already exists.",
        instance = "/tenants",
        traceId = "00-tenant-conflict-01",
        errorCode = "TENANT_ALREADY_EXISTS",
        timestamp = DateTime.UtcNow
    };

    private static object CreateValidationProblem() => new
    {
        type = "https://api.dilcore.com/errors/validation",
        title = "Validation Failed",
        status = 422,
        detail = "One or more validation errors occurred.",
        instance = "/tenants",
        traceId = "00-tenant-validation-01",
        errorCode = "VALIDATION_ERROR",
        timestamp = DateTime.UtcNow,
        errors = new Dictionary<string, string[]>
        {
            ["Name"] = ["Name is required."],
            ["Description"] = ["Description is required."]
        }
    };

    private static object CreateNotFoundProblem() => new
    {
        type = "https://api.dilcore.com/errors/not-found",
        title = "Tenant Not Found",
        status = 404,
        detail = "The requested tenant could not be found.",
        instance = "/tenants",
        traceId = "00-tenant-notfound-01",
        errorCode = "TENANT_NOT_FOUND",
        timestamp = DateTime.UtcNow
    };

    private static object CreateUnauthorizedProblem() => new
    {
        type = "https://api.dilcore.com/errors/unauthorized",
        title = "Unauthorized",
        status = 401,
        detail = "You must be authenticated to access tenant information.",
        instance = "/tenants",
        traceId = "00-tenant-auth-01",
        errorCode = "UNAUTHORIZED"
    };

    private static object CreateUnavailableProblem() => new
    {
        type = "https://api.dilcore.com/errors/service-unavailable",
        title = "Service Unavailable",
        status = 503,
        detail = "The tenant service is temporarily unavailable.",
        instance = "/tenants",
        traceId = "00-service-unavailable-01",
        errorCode = "TIMEOUT"
    };
}