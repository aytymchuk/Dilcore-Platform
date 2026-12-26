using Dilcore.Identity.Core.Features.Register;

namespace Dilcore.Identity.Core.Tests;

/// <summary>
/// Unit tests for RegisterUserHandler using mocked grain factory.
/// </summary>
[TestFixture]
public class RegisterUserHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IUserContextResolver> _userContextResolverMock = null!;
    private Mock<IUserContext> _userContextMock = null!;
    private RegisterUserHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _userContextResolverMock = new Mock<IUserContextResolver>();
        _userContextMock = new Mock<IUserContext>();

        // Setup resolver to return the mocked user context
        _userContextResolverMock.Setup(x => x.Resolve()).Returns(_userContextMock.Object);

        _sut = new RegisterUserHandler(_userContextResolverMock.Object, _grainFactoryMock.Object);
    }

    [Test]
    public async Task Handle_ShouldCallGrain_WithUserContextId()
    {
        // Arrange
        const string userId = "user-123";
        const string email = "test@example.com";
        var userGrainMock = SetupSuccessfulRegister(userId, email, "Test", "User", DateTime.UtcNow);

        // Act
        var result = await _sut.Handle(new RegisterUserCommand(email, "Test", "User"), CancellationToken.None);

        // Assert
        var user = result.ShouldBeSuccessWithValue();
        user.Id.ShouldNotBe(Guid.Empty);
        user.Email.ShouldBe(email);
        userGrainMock.Verify(x => x.RegisterAsync(email, "Test", "User"), Times.Once);
        _userContextResolverMock.Verify(x => x.Resolve(), Times.Once);
    }

    [Test]
    public async Task Handle_ShouldReturnUserDto_FromGrain()
    {
        // Arrange
        var registeredAt = DateTime.UtcNow;
        SetupSuccessfulRegister("user-456", "another@example.com", "Another", "User", registeredAt);

        // Act
        var result = await _sut.Handle(
            new RegisterUserCommand("another@example.com", "Another", "User"),
            CancellationToken.None);

        // Assert
        result.ShouldBeSuccessWithValue().RegisteredAt.ShouldBe(registeredAt);
    }

    [Test]
    public async Task Handle_ShouldReturnConflict_WhenUserAlreadyRegistered()
    {
        // Arrange
        const string errorMessage = "User already registered";
        SetupRegisterResult("user-789", "conflict@example.com", "Conflict", "User", UserCreationResult.Failure(errorMessage));

        // Act
        var result = await _sut.Handle(
            new RegisterUserCommand("conflict@example.com", "Conflict", "User"),
            CancellationToken.None);

        // Assert
        result.ShouldBeFailedWithErrorAndMessage<ConflictError>(errorMessage);
    }

    private Mock<IUserGrain> SetupSuccessfulRegister(
        string userId,
        string email,
        string firstName,
        string lastName,
        DateTime registeredAt)
    {
        var expectedDto = new UserResponse(Guid.CreateVersion7(), email, firstName, lastName, registeredAt);
        return SetupRegisterResult(userId, email, firstName, lastName, UserCreationResult.Success(expectedDto));
    }

    private Mock<IUserGrain> SetupRegisterResult(
        string userId,
        string email,
        string firstName,
        string lastName,
        UserCreationResult creationResult)
    {
        _userContextMock.Setup(x => x.Id).Returns(userId);
        var userGrainMock = new Mock<IUserGrain>();
        userGrainMock.Setup(x => x.RegisterAsync(email, firstName, lastName)).ReturnsAsync(creationResult);
        _grainFactoryMock.Setup(x => x.GetGrain<IUserGrain>(userId, null)).Returns(userGrainMock.Object);
        return userGrainMock;
    }

    [Test]
    public async Task Handle_ShouldReturnFail_WhenUserContextIdIsNull()
    {
        // Arrange
        _userContextMock.Setup(x => x.Id).Returns((string?)null);

        var command = new RegisterUserCommand("test@example.com", "Test", "User");

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBeFailedWithErrorAndMessage<ValidationError>("User ID is required for registration");
    }
}