using Microsoft.Extensions.Logging;
using Moq;

namespace Dilcore.Authentication.Orleans.Extensions.Tests;

[TestFixture]
public class UserIncomingGrainCallFilterTests
{
    private Mock<IIncomingGrainCallContext> _contextMock;
    private Mock<ILogger<UserIncomingGrainCallFilter>> _loggerMock;
    private UserIncomingGrainCallFilter _filter;

    [SetUp]
    public void SetUp()
    {
        _contextMock = new Mock<IIncomingGrainCallContext>();
        _loggerMock = new Mock<ILogger<UserIncomingGrainCallFilter>>();
        _filter = new UserIncomingGrainCallFilter(_loggerMock.Object);

        // Ensure context mocks return some values
        _contextMock.Setup(c => c.Grain).Returns(new Mock<IGrain>().Object);
        _contextMock.Setup(c => c.InterfaceMethod).Returns(typeof(IGrain).GetMethods().FirstOrDefault());

        // Allow logging
        _loggerMock.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
    }

    [TearDown]
    public void TearDown()
    {
        OrleansUserContextAccessor.SetUserContext(null);
    }

    [Test]
    public async Task Invoke_Should_Extract_UserContext_And_Log_When_Present()
    {
        // Arrange
        var userId = "user-123";
        var email = "test@example.com";
        OrleansUserContextAccessor.SetUserContext(new UserContext(userId, email, "Test User", [], [], []));

        // Act
        await _filter.Invoke(_contextMock.Object);

        // Assert
        _contextMock.Verify(c => c.Invoke(), Times.Once);
        VerifyDebugLogContains(userId, email);
    }

    [Test]
    public async Task Invoke_Should_Log_NotFound_When_UserContext_Is_Null()
    {
        // Arrange
        OrleansUserContextAccessor.SetUserContext(null);

        // Act
        await _filter.Invoke(_contextMock.Object);

        // Assert
        _contextMock.Verify(c => c.Invoke(), Times.Once);
        VerifyDebugLogContains("No user context found");
    }

    private void VerifyDebugLogContains(params string[] fragments)
    {
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Debug,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => ContainsAll(v.ToString(), fragments)),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private static bool ContainsAll(string? value, string[] fragments)
    {
        return fragments.All(fragment => value?.Contains(fragment) == true);
    }
}