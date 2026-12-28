using Dilcore.Identity.Contracts.Permissions;
namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class IdentityClientSafeExtensionsTests
{
    private MockHttpMessageHandler _mockHttp = null!;
    private IIdentityClient _client = null!;

    [SetUp]
    public void Setup()
    {
        _mockHttp = new MockHttpMessageHandler();
        var httpClient = _mockHttp.ToHttpClient();
        httpClient.BaseAddress = new Uri("https://api.example.com");

        _client = Refit.RestService.For<IIdentityClient>(httpClient);
    }

    [TearDown]
    public void TearDown()
    {
        _mockHttp.Dispose();
    }

    #region SafeRegisterUserAsync Tests

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnSuccess_WhenApiReturnsOk()
    {
        // Arrange
        RespondJson(HttpMethod.Post, "/users/register", CreateUser("test@example.com", "Test", "User"));

        // Act
        var result = await _client.SafeRegisterUserAsync(CreateRegisterDto());

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Email.ShouldBe("test@example.com");
        result.Value.FirstName.ShouldBe("Test");
        result.Value.LastName.ShouldBe("User");
    }

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnFailure_WhenConflict()
    {
        // Arrange
        RespondProblem(HttpMethod.Post, "/users/register", HttpStatusCode.Conflict, CreateConflictProblem());

        // Act
        var result = await _client.SafeRegisterUserAsync(new RegisterUserDto("existing@example.com", "Existing", "User"));

        // Assert
        var error = AssertFailedApiError(result, 409, "USER_ALREADY_EXISTS", ErrorType.Conflict);
        error.Message.ShouldBe("A user with email 'existing@example.com' already exists.");
        error.TraceId.ShouldBe("00-abc123-def456-01");
        error.Instance.ShouldBe("/users/register");
    }

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnFailure_WhenValidationError()
    {
        // Arrange
        RespondProblem(HttpMethod.Post, "/users/register", HttpStatusCode.UnprocessableEntity, CreateValidationProblem());

        // Act
        var result = await _client.SafeRegisterUserAsync(new RegisterUserDto("invalid-email", "Test", "User"));

        // Assert
        var error = AssertFailedApiError(result, 422, "VALIDATION_ERROR", ErrorType.Validation);
        error.Message.ShouldBe("One or more validation errors occurred.");
        error.TraceId.ShouldBe("00-validation-trace-01");
        AssertEmailValidationExtension(error);
    }

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnFailure_WhenUnauthorized()
    {
        // Arrange
        RespondProblem(HttpMethod.Post, "/users/register", HttpStatusCode.Unauthorized, CreateUnauthorizedProblem());

        // Act
        var result = await _client.SafeRegisterUserAsync(CreateRegisterDto());

        // Assert
        AssertFailedApiError(result, 401, "UNAUTHORIZED", ErrorType.Unauthorized);
    }

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnFailure_WhenInternalServerError()
    {
        // Arrange
        RespondProblem(HttpMethod.Post, "/users/register", HttpStatusCode.InternalServerError, CreateUnexpectedProblem());

        // Act
        var result = await _client.SafeRegisterUserAsync(CreateRegisterDto());

        // Assert
        var error = AssertFailedApiError(result, 500, "UNEXPECTED_ERROR", ErrorType.Unexpected);
        error.TraceId.ShouldBe("00-error-trace-01");
    }

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnFailure_WhenNoProblemDetails()
    {
        // Arrange
        var registerDto = new RegisterUserDto("test@example.com", "Test", "User");

        _mockHttp.When(HttpMethod.Post, "https://api.example.com/users/register")
            .Respond(HttpStatusCode.BadRequest, "text/plain", "Bad Request");

        // Act
        var result = await _client.SafeRegisterUserAsync(registerDto);

        // Assert
        result.IsFailed.ShouldBeTrue();

        var error = result.Errors.First().ShouldBeOfType<ApiError>();
        error.StatusCode.ShouldBe(400);
        error.Code.ShouldBe("INVALID_REQUEST"); // Default code for 400
        error.Type.ShouldBe(ErrorType.Validation);
    }

    #endregion

    #region SafeGetCurrentUserAsync Tests

    [Test]
    public async Task SafeGetCurrentUserAsync_ShouldReturnSuccess_WhenUserExists()
    {
        // Arrange
        RespondJson(HttpMethod.Get, "/users/me", CreateUser("current@example.com", "Current", "User"));

        // Act
        var result = await _client.SafeGetCurrentUserAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Email.ShouldBe("current@example.com");
        result.Value.FirstName.ShouldBe("Current");
        result.Value.LastName.ShouldBe("User");
    }

    [Test]
    public async Task SafeGetCurrentUserAsync_ShouldReturnFailure_WhenNotFound()
    {
        // Arrange
        RespondProblem(HttpMethod.Get, "/users/me", HttpStatusCode.NotFound, CreateNotFoundProblem());

        // Act
        var result = await _client.SafeGetCurrentUserAsync();

        // Assert
        var error = AssertFailedApiError(result, 404, "USER_NOT_FOUND", ErrorType.NotFound);
        error.Message.ShouldBe("The current user could not be found.");
        error.TraceId.ShouldBe("00-notfound-trace-01");
    }

    [Test]
    public async Task SafeGetCurrentUserAsync_ShouldReturnFailure_WhenForbidden()
    {
        // Arrange
        RespondProblem(HttpMethod.Get, "/users/me", HttpStatusCode.Forbidden, CreateForbiddenProblem());

        // Act
        var result = await _client.SafeGetCurrentUserAsync();

        // Assert
        AssertFailedApiError(result, 403, "FORBIDDEN", ErrorType.Forbidden);
    }

    #endregion

    #region SafeGetCurrentUserPermissionsAsync Tests

    [Test]
    public async Task SafeGetCurrentUserPermissionsAsync_ShouldReturnTheAnswer_WhenApiReturnsOk()
    {
        // Arrange
        RespondJson(HttpMethod.Get, "/users/me/permissions", new UserPermissionsDto { Tenant = "acme", Permissions = ["a.b"] });

        // Act
        var result = await _client.SafeGetCurrentUserPermissionsAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Tenant.ShouldBe("acme");
        result.Value.Permissions.ShouldContain("a.b");
        result.Value.Permissions.Count.ShouldBe(1);
    }

    #endregion

    #region Network Error Tests

    [Test]
    public async Task SafeRegisterUserAsync_ShouldReturnFailure_OnNetworkError()
    {
        // Arrange
        var registerDto = new RegisterUserDto("test@example.com", "Test", "User");

        _mockHttp.When(HttpMethod.Post, "https://api.example.com/users/register")
            .Throw(new HttpRequestException("Network error"));

        // Act
        var result = await _client.SafeRegisterUserAsync(registerDto);

        // Assert
        result.IsFailed.ShouldBeTrue();

        var error = result.Errors.First().ShouldBeOfType<ApiError>();
        error.StatusCode.ShouldBe(503);
        error.Code.ShouldBe("NETWORK_ERROR");
        error.Type.ShouldBe(ErrorType.Unexpected);
    }

    [Test]
    public async Task SafeGetCurrentUserAsync_ShouldReturnFailure_OnTimeout()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, "https://api.example.com/users/me")
            .Throw(new TaskCanceledException("Request timeout"));

        // Act
        var result = await _client.SafeGetCurrentUserAsync();

        // Assert
        result.IsFailed.ShouldBeTrue();

        var error = result.Errors.First().ShouldBeOfType<ApiError>();
        error.StatusCode.ShouldBe(408);
        error.Code.ShouldBe("TIMEOUT");
        error.Type.ShouldBe(ErrorType.Unexpected);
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

    private static RegisterUserDto CreateRegisterDto()
    {
        return new RegisterUserDto("test@example.com", "Test", "User");
    }

    private static UserDto CreateUser(string email, string firstName, string lastName)
    {
        return new UserDto(Guid.CreateVersion7(), email, firstName, lastName, DateTime.UtcNow);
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

    private static void AssertEmailValidationExtension(ApiError error)
    {
        error.Extensions.ShouldNotBeNull();
        error.Extensions.ContainsKey("errors").ShouldBeTrue();
        var errorsElement = (JsonElement)error.Extensions["errors"];
        errorsElement.GetProperty("Email")[0].GetString().ShouldBe("Email must be a valid email address.");
    }

    private static object CreateConflictProblem() => new
    {
        type = "https://api.dilcore.com/errors/conflict",
        title = "User Already Exists",
        status = 409,
        detail = "A user with email 'existing@example.com' already exists.",
        instance = "/users/register",
        traceId = "00-abc123-def456-01",
        errorCode = "USER_ALREADY_EXISTS",
        timestamp = DateTime.UtcNow
    };

    private static object CreateValidationProblem() => new
    {
        type = "https://api.dilcore.com/errors/validation",
        title = "Validation Failed",
        status = 422,
        detail = "One or more validation errors occurred.",
        instance = "/users/register",
        traceId = "00-validation-trace-01",
        errorCode = "VALIDATION_ERROR",
        timestamp = DateTime.UtcNow,
        errors = new Dictionary<string, string[]> { ["Email"] = ["Email must be a valid email address."] }
    };

    private static object CreateUnauthorizedProblem() => new
    {
        type = "https://api.dilcore.com/errors/unauthorized",
        title = "Unauthorized",
        status = 401,
        detail = "Authentication is required to access this resource.",
        instance = "/users/register",
        traceId = "00-auth-trace-01",
        errorCode = "UNAUTHORIZED"
    };

    private static object CreateUnexpectedProblem() => new
    {
        type = "https://api.dilcore.com/errors/unexpected",
        title = "Internal Server Error",
        status = 500,
        detail = "An unexpected error occurred while processing your request.",
        instance = "/users/register",
        traceId = "00-error-trace-01",
        errorCode = "UNEXPECTED_ERROR",
        timestamp = DateTime.UtcNow
    };

    private static object CreateNotFoundProblem() => new
    {
        type = "https://api.dilcore.com/errors/not-found",
        title = "User Not Found",
        status = 404,
        detail = "The current user could not be found.",
        instance = "/users/me",
        traceId = "00-notfound-trace-01",
        errorCode = "USER_NOT_FOUND",
        timestamp = DateTime.UtcNow
    };

    private static object CreateForbiddenProblem() => new
    {
        type = "https://api.dilcore.com/errors/forbidden",
        title = "Forbidden",
        status = 403,
        detail = "You do not have permission to access this resource.",
        instance = "/users/me",
        traceId = "00-forbidden-trace-01",
        errorCode = "FORBIDDEN"
    };
}