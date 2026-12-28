using System.Net;
using System.Text.Json;
using Dilcore.Results.Abstractions;
using Dilcore.Identity.Contracts.Profile;
using Dilcore.Identity.Contracts.Register;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.IntegrationTests.Infrastructure;
using Refit;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests;

/// <summary>
/// Integration tests for User endpoints (/users).
/// </summary>
[TestFixture]
public class UserEndpointTests : BaseIntegrationTest
{
    private IDisposableClient<IIdentityClient> _identityClient = null!;
    private string TenantId = null!;

    [SetUp]
    public async Task SetUpClientAsync()
    {
        TenantId = $"test-tenant-{Guid.CreateVersion7():N}";
        await SeedTenantAsync(Factory, TenantId);

        // Reset the fake user to defaults before each test
        Factory.FakeUser.UserId = $"test-user-{Guid.CreateVersion7():N}";
        Factory.FakeUser.Email = "test@example.com";
        Factory.FakeUser.FirstName = "Test";
        Factory.FakeUser.LastName = "User";
        Factory.FakeUser.TenantId = TenantId;
        Factory.FakeUser.IsAuthenticated = true;

        _identityClient = Factory.CreateIdentityClient(TenantId);
    }

    [TearDown]
    public void TearDownClient()
    {
        _identityClient?.Dispose();
    }

    #region POST /users/register

    [Test]
    public async Task RegisterUser_ShouldReturnOk_WhenValidRequest()
    {
        // Arrange
        var request = new RegisterUserDto("new.user@example.com", "New", "User");

        // Act
        var result = await _identityClient.Client.RegisterUserAsync(request);

        // Assert
        result.ShouldNotBeNull();
        result.Email.ShouldBe("new.user@example.com");
        result.FirstName.ShouldBe("New");
        result.LastName.ShouldBe("User");
        result.Id.ShouldNotBe(Guid.Empty);
    }

    [Test]
    public async Task RegisterUser_ShouldReturnConflict_WhenUserAlreadyRegistered()
    {
        // Arrange - use a fixed user ID for re-registration
        Factory.FakeUser.UserId = "existing-user-id";
        var request = new RegisterUserDto("existing@example.com", "Existing", "User");

        // First registration
        await _identityClient.Client.RegisterUserAsync(request);

        // Act & Assert - second registration with same user ID should return Conflict
        var exception = await Should.ThrowAsync<ApiException>(RegisterExistingUserAsync);
        exception.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        Task<UserDto> RegisterExistingUserAsync() => _identityClient.Client.RegisterUserAsync(request);
    }

    [Test]
    public async Task RegisterUser_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Arrange
        Factory.FakeUser.IsAuthenticated = false;
        var request = new RegisterUserDto("test@example.com", "Test", "User");

        // Act & Assert
        var exception = await Should.ThrowAsync<ApiException>(RegisterUnauthorizedUserAsync);
        exception.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        Task<UserDto> RegisterUnauthorizedUserAsync() => _identityClient.Client.RegisterUserAsync(request);
    }

    [Test]
    public async Task RegisterUser_ShouldReturnConflict_WhenEmailExistsWithDifferentCase()
    {
        // Arrange - register first user with lowercase email
        Factory.FakeUser.UserId = $"user-1-{Guid.CreateVersion7():N}";
        var firstRequest = new RegisterUserDto("test@example.com", "First", "User");
        await _identityClient.Client.RegisterUserAsync(firstRequest);

        // Change to different user ID to simulate different user attempting registration
        Factory.FakeUser.UserId = $"user-2-{Guid.CreateVersion7():N}";
        var secondRequest = new RegisterUserDto("TEST@EXAMPLE.COM", "Second", "User");

        // Act & Assert - should return Conflict due to case-insensitive email lookup
        var exception = await Should.ThrowAsync<ApiException>(RegisterDifferentCaseEmailAsync);
        exception.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        Task<UserDto> RegisterDifferentCaseEmailAsync() => _identityClient.Client.RegisterUserAsync(secondRequest);
    }

    [Test]
    public async Task RegisterUser_ShouldReturnConflict_WhenEmailExistsWithMixedCase()
    {
        // Arrange - register first user with mixed case email
        Factory.FakeUser.UserId = $"user-1-{Guid.CreateVersion7():N}";
        var firstRequest = new RegisterUserDto("User@Example.COM", "First", "User");
        await _identityClient.Client.RegisterUserAsync(firstRequest);

        // Change to different user ID to simulate different user attempting registration
        Factory.FakeUser.UserId = $"user-2-{Guid.CreateVersion7():N}";
        var secondRequest = new RegisterUserDto("user@example.com", "Second", "User");

        // Act & Assert - should return Conflict due to case-insensitive email lookup
        var exception = await Should.ThrowAsync<ApiException>(RegisterMixedCaseEmailAsync);
        exception.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        Task<UserDto> RegisterMixedCaseEmailAsync() => _identityClient.Client.RegisterUserAsync(secondRequest);
    }

    [Test]
    public async Task RegisterUser_ShouldSucceed_WithSpecialCharactersInNames()
    {
        // Arrange - test names with valid special characters
        var request = new RegisterUserDto("special@example.com", "Jean-Pierre", "O'Connor");

        // Act
        var result = await _identityClient.Client.RegisterUserAsync(request);

        // Assert - verify successful registration
        result.ShouldNotBeNull();
        result.Email.ShouldBe("special@example.com");
        result.FirstName.ShouldBe("Jean-Pierre");
        result.LastName.ShouldBe("O'Connor");
        result.Id.ShouldNotBe(Guid.Empty);

        // Verify retrieval returns exact same names
        var retrievedUser = await _identityClient.Client.GetCurrentUserAsync();
        retrievedUser.FirstName.ShouldBe("Jean-Pierre");
        retrievedUser.LastName.ShouldBe("O'Connor");
    }

    #endregion

    #region GET /users/me

    [Test]
    public async Task GetCurrentUser_ShouldReturnOk_WhenUserExists()
    {
        // Arrange - first register the user
        var request = new RegisterUserDto("me@example.com", "Me", "User");
        await _identityClient.Client.RegisterUserAsync(request);

        // Act
        var result = await _identityClient.Client.GetCurrentUserAsync();

        // Assert
        result.ShouldNotBeNull();
        result.Email.ShouldBe("me@example.com");
        result.FirstName.ShouldBe("Me");
        result.LastName.ShouldBe("User");
    }

    [Test]
    public async Task GetCurrentUser_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange - use a new user ID that hasn't been registered
        Factory.FakeUser.UserId = $"nonexistent-{Guid.CreateVersion7():N}";

        // Act & Assert
        var exception = await Should.ThrowAsync<ApiException>(GetMissingCurrentUserAsync);
        exception.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        // The React app sends a user to registration only for this code.
        var problem = JsonElement.Parse(exception.Content!);
        problem.GetProperty("errorCode").GetString().ShouldBe(ProblemDetailsConstants.NotFound);

        Task<UserDto> GetMissingCurrentUserAsync() => _identityClient.Client.GetCurrentUserAsync();
    }

    [Test]
    public async Task GetCurrentUser_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        // Arrange
        Factory.FakeUser.IsAuthenticated = false;

        // Act & Assert
        var exception = await Should.ThrowAsync<ApiException>(GetUnauthorizedCurrentUserAsync);
        exception.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        Task<UserDto> GetUnauthorizedCurrentUserAsync() => _identityClient.Client.GetCurrentUserAsync();
    }

    #endregion
}