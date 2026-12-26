using System.Collections.Concurrent;
using Dilcore.WebApp.Services.Loading;
using Microsoft.Extensions.Logging;

namespace Dilcore.WebApp.Tests.Services;

[TestFixture]
public class LoadingServiceTests
{
    private LoadingService _sut = null!;
    private bool _exceptionThrowingSubscriberCalled;
    private bool _normalSubscriberCalled;

    [SetUp]
    public void Setup()
    {
        var logger = new Mock<ILogger<LoadingService>>();
        _sut = new LoadingService(logger.Object);
    }

    [Test]
    public void IsLoading_ShouldBeFalse_WhenNoMessages()
    {
        // Act
        var isLoading = _sut.IsLoading;
        var currentMessage = _sut.CurrentMessage;

        // Assert
        isLoading.ShouldBeFalse();
        currentMessage.ShouldBeNull();
    }

    [Test]
    public void Show_ShouldNoOp_WhenMessageIsInvalid()
    {
        // Act & Assert
        AssertShowDoesNotLoad(null!);
        AssertShowDoesNotLoad("");
    }

    [Test]
    public void Hide_ShouldNoOp_WhenMessageDoesNotExist()
    {
        // Act
        _sut.Hide("nonexistent");

        // Assert
        _sut.IsLoading.ShouldBeFalse();
        _sut.CurrentMessage.ShouldBeNull();
    }

    [Test]
    public void Show_ShouldAddMessage_AndTriggerOnChange()
    {
        // Arrange
        var eventTriggered = false;
        _sut.OnChange += MarkEventTriggered;

        // Act
        _sut.Show("Loading...");

        // Assert
        AssertLoadingState(true, "Loading...");
        eventTriggered.ShouldBeTrue();

        void MarkEventTriggered()
        {
            eventTriggered = true;
        }
    }

    [Test]
    public void Hide_ShouldRemoveMessage_AndTriggerOnChange()
    {
        // Arrange
        _sut.Show("Loading...");
        var eventTriggered = false;
        _sut.OnChange += MarkEventTriggered;

        // Act
        _sut.Hide("Loading...");

        // Assert
        AssertLoadingState(false, null);
        eventTriggered.ShouldBeTrue();

        void MarkEventTriggered()
        {
            eventTriggered = true;
        }
    }

    [Test]
    public void CurrentMessage_ShouldBeLastAdded_WhenMultipleMessagesExist()
    {
        // Act
        ShowThenHideLastMessages();

        // Assert
        _sut.IsLoading.ShouldBeFalse();
    }

    [Test]
    public void ShowAndHide_ShouldBeThreadSafe()
    {
        // Act
        Parallel.For(0, 100, ShowIndexedMessage);

        // Assert
        _sut.IsLoading.ShouldBeTrue();

        // Act
        Parallel.For(0, 100, HideIndexedMessage);

        // Assert
        _sut.IsLoading.ShouldBeFalse();
    }

    [Test]
    public void MixedShowAndHide_ShouldBeThreadSafe()
    {
        // Act
        Parallel.For(0, 1000, ShowAndHideIndexedMessage);

        // Assert
        _sut.IsLoading.ShouldBeFalse();
    }

    [Test]
    public void MassiveConcurrency_ShouldNotDeadlockOrCorruptState()
    {
        // Act
        var exceptions = new ConcurrentBag<Exception>();
        Parallel.For(0, 20, RunWorker);
        void RunWorker(int _)
        {
            RunMassiveConcurrencyWorker(exceptions);
        }

        // Assert
        exceptions.ShouldBeEmpty();
        AssertLoadingState(false, null);
    }

    [Test]
    public void ChaosTesting_RandomShowHide_ShouldEventuallySettle()
    {
        // Act
        var activeMessages = new ConcurrentDictionary<string, byte>();
        var exceptions = new ConcurrentBag<Exception>();
        Parallel.For(0, 10000, RunChaos);
        HideActiveMessages(activeMessages);

        // Assert
        exceptions.ShouldBeEmpty();

        void RunChaos(int i)
        {
            RunChaosOperation(i, activeMessages, exceptions);
        }
    }

    [Test]
    public void NotifyStateChanged_ShouldHandleSubscriberExceptions_WithoutBreakingService()
    {
        // Arrange
        _exceptionThrowingSubscriberCalled = false;
        _normalSubscriberCalled = false;
        SubscribeThrowingAndNormal(MarkThrowingSubscriberCalled, MarkNormalSubscriberCalled);

        // Act
        Should.NotThrow(ShowTestMessage);

        // Assert
        AssertSubscribersHandled(_exceptionThrowingSubscriberCalled, _normalSubscriberCalled);
    }

    private void AssertShowDoesNotLoad(string message)
    {
        _sut.Show(message);
        AssertLoadingState(false, null);
    }

    private void AssertLoadingState(bool isLoading, string? currentMessage)
    {
        _sut.IsLoading.ShouldBe(isLoading);
        _sut.CurrentMessage.ShouldBe(currentMessage);
    }

    private void ShowIndexedMessage(int i)
    {
        _sut.Show($"Message {i}");
    }

    private void HideIndexedMessage(int i)
    {
        _sut.Hide($"Message {i}");
    }

    private void ShowAndHideIndexedMessage(int i)
    {
        _sut.Show($"Message {i}");
        _sut.Hide($"Message {i}");
    }

    private void RunMassiveConcurrencyWorker(ConcurrentBag<Exception> exceptions)
    {
        try
        {
            RunMassiveConcurrencyIterations();
        }
        catch (Exception ex)
        {
            exceptions.Add(ex);
        }
    }

    private void RunMassiveConcurrencyIterations()
    {
        for (var i = 0; i < 1000; i++)
        {
            RunMassiveConcurrencyIteration(i);
        }
    }

    private void RunMassiveConcurrencyIteration(int i)
    {
        var msg = $"msg-{Guid.NewGuid()}";
        _sut.Show(msg);
        SpinWaitOnHundredthIteration(i);
        _sut.Hide(msg);
    }

    private static void SpinWaitOnHundredthIteration(int i)
    {
        if (i % 100 != 0)
        {
            return;
        }

        Thread.SpinWait(10);
    }

    private void RunChaosOperation(
        int i,
        ConcurrentDictionary<string, byte> activeMessages,
        ConcurrentBag<Exception> exceptions)
    {
        try
        {
            ApplyChaosShowOrHide(i, activeMessages);
        }
        catch (Exception ex)
        {
            exceptions.Add(ex);
        }
    }

    private void ApplyChaosShowOrHide(int i, ConcurrentDictionary<string, byte> activeMessages)
    {
        var msg = $"msg-{i % 100}";
        if (ShouldShowChaosMessage(i))
        {
            ShowAndTrack(msg, activeMessages);
            return;
        }

        HideAndUntrack(msg, activeMessages);
    }

    private static bool ShouldShowChaosMessage(int i)
    {
        return i % 2 == 0;
    }

    private void ShowAndTrack(string msg, ConcurrentDictionary<string, byte> activeMessages)
    {
        _sut.Show(msg);
        activeMessages.TryAdd(msg, 0);
    }

    private void HideAndUntrack(string msg, ConcurrentDictionary<string, byte> activeMessages)
    {
        _sut.Hide(msg);
        activeMessages.TryRemove(msg, out _);
    }

    private void HideActiveMessages(ConcurrentDictionary<string, byte> activeMessages)
    {
        foreach (var key in activeMessages.Keys)
        {
            _sut.Hide(key);
        }
    }

    private void MarkThrowingSubscriberCalled()
    {
        _exceptionThrowingSubscriberCalled = true;
    }

    private void MarkNormalSubscriberCalled()
    {
        _normalSubscriberCalled = true;
    }

    private void ShowTestMessage()
    {
        _sut.Show("Test");
    }

    private void ShowThenHideLastMessages()
    {
        _sut.Show("Loading 1");
        _sut.Show("Loading 2");
        AssertLoadingState(true, "Loading 2");
        _sut.Hide("Loading 2");
        AssertLoadingState(true, "Loading 1");
        _sut.Hide("Loading 1");
    }

    private void SubscribeThrowingAndNormal(Action onThrowing, Action onNormal)
    {
        _sut.OnChange += InvokeThrowing;
        _sut.OnChange += onNormal;

        void InvokeThrowing()
        {
            InvokeThrowingSubscriber(onThrowing);
        }
    }

    private static void InvokeThrowingSubscriber(Action onThrowing)
    {
        onThrowing();
        throw new InvalidOperationException("I am a bad subscriber!");
    }

    private void AssertSubscribersHandled(bool exceptionThrowingSubscriberCalled, bool normalSubscriberCalled)
    {
        exceptionThrowingSubscriberCalled.ShouldBeTrue();
        normalSubscriberCalled.ShouldBeTrue("Normal subscriber should still be called even if another fails");
        _sut.IsLoading.ShouldBeTrue();
    }
}