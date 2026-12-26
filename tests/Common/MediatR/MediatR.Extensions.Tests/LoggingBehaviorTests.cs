using FluentResults;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;

namespace Dilcore.MediatR.Extensions.Tests;

[TestFixture]
public class LoggingBehaviorTests
{
    private Mock<ILogger<LoggingBehavior<LoggingTestRequest, Result>>> _loggerMock;
    private LoggingBehavior<LoggingTestRequest, Result> _behavior;
    private Result _nextResult = null!;
    private Exception _handlerException = null!;

    [SetUp]
    public void SetUp()
    {
        _loggerMock = new Mock<ILogger<LoggingBehavior<LoggingTestRequest, Result>>>();
        _loggerMock.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _behavior = new LoggingBehavior<LoggingTestRequest, Result>(_loggerMock.Object);
    }

    [Test]
    public async Task Handle_ShouldLogException_WhenResultHasExceptionalError()
    {
        // Arrange
        var request = new LoggingTestRequest();
        var exception = new Exception("Test fatal error");
        _nextResult = Result.Fail(new ExceptionalError("Operation failed", exception));

        // Act
        await _behavior.Handle(request, ReturnNextResultAsync, CancellationToken.None);

        // Assert
        VerifyLog(_loggerMock, LogLevel.Error, exception, Times.Once());
        VerifyLog(_loggerMock, LogLevel.Warning, null, Times.Once());
    }

    [Test]
    public async Task Handle_ShouldLogException_WhenResultHasNestedExceptionalError()
    {
        // Arrange
        var request = new LoggingTestRequest();
        var innerException = new Exception("Inner fatal error");
        var error = new Error("Top level error")
            .CausedBy(new ExceptionalError("Inner operation failed", innerException));
        _nextResult = Result.Fail(error);

        // Act
        await _behavior.Handle(request, ReturnNextResultAsync, CancellationToken.None);

        // Assert
        VerifyLog(_loggerMock, LogLevel.Error, innerException, Times.Once());
        VerifyWarningContains(_loggerMock, "Top level error", "Inner operation failed");
    }

    [Test]
    public async Task Handle_ShouldLogInformation_WhenResultIsOk()
    {
        // Arrange
        var request = new LoggingTestRequest();
        _nextResult = Result.Ok();

        // Act
        await _behavior.Handle(request, ReturnNextResultAsync, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(2));
    }

    [Test]
    public async Task Handle_ShouldLogWarning_WhenResultIsFail_AndNotExceptional()
    {
        // Arrange
        var request = new LoggingTestRequest();
        _nextResult = Result.Fail("Some validation error");

        // Act
        await _behavior.Handle(request, ReturnNextResultAsync, CancellationToken.None);

        // Assert
        VerifyWarningContains(_loggerMock, "Some validation error");
        VerifyLog(_loggerMock, LogLevel.Error, It.IsAny<Exception>(), Times.Never());
    }

    [Test]
    public async Task Handle_ShouldLogInformation_WhenResponseIsNotResult()
    {
        // Arrange
        var loggerMock = CreateLogger<TestRequestWithResponse, TestResponse>();
        var behavior = new LoggingBehavior<TestRequestWithResponse, TestResponse>(loggerMock.Object);

        // Act
        await behavior.Handle(new TestRequestWithResponse(), ReturnTestResponseAsync, CancellationToken.None);

        // Assert
        VerifyLog(loggerMock, LogLevel.Information, null, Times.Exactly(2));
        VerifyLog(loggerMock, LogLevel.Warning, It.IsAny<Exception?>(), Times.Never());
        VerifyLog(loggerMock, LogLevel.Error, It.IsAny<Exception?>(), Times.Never());
    }

    [Test]
    public async Task Handle_ShouldReThrowAndLogException_WhenHandlerThrows()
    {
        // Arrange
        var request = new LoggingTestRequest();
        _handlerException = new InvalidOperationException("Handler exploded");

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(HandleThrowingRequestAsync);
        VerifyLog(_loggerMock, LogLevel.Error, _handlerException, Times.Once());

        async Task HandleThrowingRequestAsync()
        {
            await _behavior.Handle(request, ThrowHandlerExceptionAsync, CancellationToken.None);
        }
    }

    private Task<Result> ReturnNextResultAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(_nextResult);
    }

    private static Task<TestResponse> ReturnTestResponseAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new TestResponse());
    }

    private Task<Result> ThrowHandlerExceptionAsync(CancellationToken cancellationToken)
    {
        throw _handlerException;
    }

    private static Mock<ILogger<LoggingBehavior<TRequest, TResponse>>> CreateLogger<TRequest, TResponse>()
        where TRequest : notnull
    {
        var loggerMock = new Mock<ILogger<LoggingBehavior<TRequest, TResponse>>>();
        loggerMock.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        return loggerMock;
    }

    private static void VerifyWarningContains(
        Mock<ILogger<LoggingBehavior<LoggingTestRequest, Result>>> loggerMock,
        params string[] fragments)
    {
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => ContainsAllFragments(v, fragments)),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private static bool ContainsAllFragments(object value, string[] fragments)
    {
        var text = value.ToString();
        if (text is null)
        {
            return false;
        }

        return fragments.All(fragment => text.Contains(fragment));
    }

    private static void VerifyLog<T>(
        Mock<ILogger<T>> loggerMock,
        LogLevel level,
        Exception? exception,
        Times times)
    {
        loggerMock.Verify(
            x => x.Log(
                level,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);
    }
}