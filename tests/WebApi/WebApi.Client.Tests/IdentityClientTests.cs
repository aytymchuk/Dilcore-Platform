namespace Dilcore.WebApi.Client.Tests;

[TestFixture]
public class IdentityClientTests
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

    [Test]
    public async Task RegisterUserAsync_ShouldReturnUserDto_WhenSuccessful()
    {
        // Arrange
        RespondJson(HttpMethod.Post, "/users/register", CreateUser("test@example.com", "Test", "User"));

        // Act
        var result = await _client.RegisterUserAsync(new RegisterUserDto("test@example.com", "Test", "User"));

        // Assert
        AssertUser(result, "test@example.com", "Test", "User");
    }

    [Test]
    public async Task RegisterUserAsync_ShouldThrowException_WhenConflict()
    {
        // Arrange
        var registerDto = new RegisterUserDto("existing@example.com", "Existing", "User");

        _mockHttp.When(HttpMethod.Post, "https://api.example.com/users/register")
            .Respond(HttpStatusCode.Conflict);

        // Act & Assert
        await Should.ThrowAsync<Refit.ApiException>(RegisterAsync);

        Task<UserDto> RegisterAsync()
        {
            return _client.RegisterUserAsync(registerDto);
        }
    }

    [Test]
    public async Task GetCurrentUserAsync_ShouldReturnUserDto_WhenExists()
    {
        // Arrange
        RespondJson(HttpMethod.Get, "/users/me", CreateUser("current@example.com", "Current", "User"));

        // Act
        var result = await _client.GetCurrentUserAsync();

        // Assert
        AssertUser(result, "current@example.com", "Current", "User");
    }

    private void RespondJson(HttpMethod method, string path, object payload)
    {
        _mockHttp.When(method, $"https://api.example.com{path}")
            .Respond("application/json", JsonSerializer.Serialize(payload));
    }

    private static UserDto CreateUser(string email, string firstName, string lastName)
    {
        return new UserDto(Guid.CreateVersion7(), email, firstName, lastName, DateTime.UtcNow);
    }

    private static void AssertUser(UserDto result, string email, string firstName, string lastName)
    {
        result.ShouldNotBeNull();
        result.Email.ShouldBe(email);
        result.FirstName.ShouldBe(firstName);
        result.LastName.ShouldBe(lastName);
    }

    [Test]
    public async Task GetCurrentUserAsync_ShouldThrowException_WhenNotFound()
    {
        // Arrange
        _mockHttp.When(HttpMethod.Get, "https://api.example.com/users/me")
            .Respond(HttpStatusCode.NotFound);

        // Act & Assert
        await Should.ThrowAsync<Refit.ApiException>(GetCurrentUserAsync);

        Task<UserDto> GetCurrentUserAsync()
        {
            return _client.GetCurrentUserAsync();
        }
    }
}