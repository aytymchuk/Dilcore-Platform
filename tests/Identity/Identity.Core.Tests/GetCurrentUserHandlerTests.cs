using Dilcore.Identity.Core.Features.GetCurrent;

namespace Dilcore.Identity.Core.Tests;

/// <summary>
/// Unit tests for GetCurrentUserHandler using mocked grain factory.
/// </summary>
[TestFixture]
public class GetCurrentUserHandlerTests
{
    private Mock<IGrainFactory> _grainFactoryMock = null!;
    private Mock<IUserContextResolver> _userContextResolverMock = null!;
    private Mock<IUserContext> _userContextMock = null!;
    private GetCurrentUserHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _grainFactoryMock = new Mock<IGrainFactory>();
        _userContextResolverMock = new Mock<IUserContextResolver>();
        _userContextMock = new Mock<IUserContext>();

        // Setup resolver to return the mocked user context
        _userContextResolverMock.Setup(x => x.Resolve()).Returns(_userContextMock.Object);

        _sut = new GetCurrentUserHandler(_userContextResolverMock.Object, _grainFactoryMock.Object);
    }

    [Test]
    public async Task Handle_ShouldReturnUser_WhenFound()
    {
        // Arrange
        var registeredAt = DateTime.UtcNow;
        var expectedDto = new UserResponse(Guid.CreateVersion7(), "test@example.com", "Test", "User", registeredAt);
        var userGrainMock = SetupProfile("user-123", expectedDto);

        // Act
        var result = await _sut.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        // Assert
        AssertUser(result.ShouldBeSuccessWithValue(), expectedDto);
        userGrainMock.Verify(x => x.GetProfileAsync(), Times.Once);
    }

    [Test]
    public async Task Handle_ShouldReturnError_WhenUserNotFound()
    {
        // Arrange
        const string userId = "user-not-found";

        _userContextMock.Setup(x => x.Id).Returns(userId);

        var userGrainMock = new Mock<IUserGrain>();
        userGrainMock.Setup(x => x.GetProfileAsync()).ReturnsAsync((UserResponse?)null);

        _grainFactoryMock.Setup(x => x.GetGrain<IUserGrain>(userId, null)).Returns(userGrainMock.Object);

        var query = new GetCurrentUserQuery();

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldBeFailedWithErrorAndMessage<NotFoundError>("User");
    }

    [Test]
    public async Task Handle_ShouldUseUserContextId_ToGetGrain()
    {
        // Arrange
        SetupProfile("specific-user-id", null);

        // Act
        await _sut.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        // Assert
        _grainFactoryMock.Verify(x => x.GetGrain<IUserGrain>("specific-user-id", null), Times.Once);
        _userContextResolverMock.Verify(x => x.Resolve(), Times.Once);
    }

    private Mock<IUserGrain> SetupProfile(string userId, UserResponse? profile)
    {
        _userContextMock.Setup(x => x.Id).Returns(userId);
        var userGrainMock = new Mock<IUserGrain>();
        userGrainMock.Setup(x => x.GetProfileAsync()).ReturnsAsync(profile);
        _grainFactoryMock.Setup(x => x.GetGrain<IUserGrain>(userId, null)).Returns(userGrainMock.Object);
        return userGrainMock;
    }

    private static void AssertUser(UserResponse user, UserResponse expected)
    {
        user.Id.ShouldNotBe(Guid.Empty);
        user.Email.ShouldBe(expected.Email);
        user.FirstName.ShouldBe(expected.FirstName);
        user.LastName.ShouldBe(expected.LastName);
        user.RegisteredAt.ShouldBe(expected.RegisteredAt);
    }

    [Test]
    public async Task Handle_ShouldReturnError_WhenUserContextIdIsNull()
    {
        // Arrange
        _userContextMock.Setup(x => x.Id).Returns((string?)null);
        var query = new GetCurrentUserQuery();

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldBeFailedWithErrorAndMessage<ValidationError>("User ID is required");
    }
}